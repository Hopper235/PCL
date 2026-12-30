Imports System.ComponentModel
Imports System.Runtime.InteropServices
Imports System.Windows.Interop
Imports System.Windows.Media
Imports Microsoft.Win32

'PCL is a layered window with a transparent resize band outside BorderForm.
'Blur on its HWND would also blur that band. Keep the compositor surface
'behind the visible frame instead, leaving all input and layout in PCL.
Friend NotInheritable Class WindowBackdrop
    Private ReadOnly Host As Window
    Private ReadOnly Source As HwndSource
    Private ReadOnly Frame As Border
    Private ReadOnly Body As Grid
    Private ReadOnly Outer As Grid
    Private ReadOnly Sidebar As FrameworkElement
    Private ReadOnly Launch As PageLaunchLeft
    Private ReadOnly Edge As New Border With {
        .IsHitTestVisible = False, .Visibility = Visibility.Collapsed,
        .CornerRadius = New CornerRadius(0, 0, 6, 6),
        .BorderThickness = New Thickness(1),
        .BorderBrush = New SolidColorBrush(Color.FromArgb(150, 255, 255, 255))}
    Private ReadOnly Motion As DependencyPropertyDescriptor =
        DependencyPropertyDescriptor.FromProperty(UIElement.RenderTransformProperty, GetType(Grid))
    Private ReadOnly Background As DependencyPropertyDescriptor =
        DependencyPropertyDescriptor.FromProperty(Panel.BackgroundProperty, GetType(Grid))
    Private ReadOnly OnSync As EventHandler = AddressOf AfterLayout
    Private ReadOnly OnSize As SizeChangedEventHandler = AddressOf AfterLayout
    Private ReadOnly OnVisibility As DependencyPropertyChangedEventHandler = AddressOf Sync
    Private ReadOnly OnPage As RoutedEventHandler = AddressOf AfterLayout
    Private ReadOnly OnClose As EventHandler = AddressOf Detach
    Private Underlay As HwndSource
    Private Original, Tint As Brush
    Private Updating, Stopped, Enabled, Queued, AtHome As Boolean

    Friend Shared Sub Attach(Window As Window)
        Dim Hwnd = TryCast(PresentationSource.FromVisual(Window), HwndSource)
        If Hwnd Is Nothing Then Return
        Dim Glass As New WindowBackdrop(Window, Hwnd)
        Glass.Start()
    End Sub

    Private Sub New(Window As Window, Hwnd As HwndSource)
        Host = Window
        Source = Hwnd
        Frame = DirectCast(Window.FindName("BorderForm"), Border)
        Body = DirectCast(Window.FindName("PanForm"), Grid)
        Outer = DirectCast(Window.FindName("PanBack"), Grid)
        Sidebar = DirectCast(Window.FindName("RectLeftBackground"), FrameworkElement)
        Launch = TryCast(DirectCast(Window.FindName("PanMainLeft"), Border).Child, PageLaunchLeft)
    End Sub

    Private Sub Start()
        Grid.SetRow(Edge, 1)
        Panel.SetZIndex(Edge, 1)
        Body.Children.Add(Edge)
        AddHandler Host.Closed, OnClose
        AddHandler Host.IsVisibleChanged, OnVisibility
        AddHandler Host.StateChanged, OnSync
        AddHandler Frame.SizeChanged, OnSize
        Motion.AddValueChanged(Outer, OnSync)
        Background.AddValueChanged(Body, OnSync)
        If Launch IsNot Nothing Then
            AddHandler Launch.Loaded, OnPage
            AddHandler Launch.Unloaded, OnPage
        End If
        Source.AddHook(AddressOf WindowMessage)
        ReadPreferences()
    End Sub

    Private Sub ReadPreferences()
        If Stopped Then Return
        Try
            Enabled = Not SystemParameters.HighContrast AndAlso
                Not SystemParameters.IsRemoteSession AndAlso
                CInt(Registry.GetValue("HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                                      "EnableTransparency", 1)) <> 0 AndAlso
                CInt(Registry.GetValue("HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion",
                                      "CurrentBuildNumber", 0)) >= 10240
            Sync()
        Catch ex As Exception
            Fail(ex)
        End Try
    End Sub

    Private Function WindowMessage(Hwnd As IntPtr, Msg As Integer, WParam As IntPtr, LParam As IntPtr,
                                   ByRef Handled As Boolean) As IntPtr
        Select Case Msg
            Case &H47, &H6 'WM_WINDOWPOSCHANGED, WM_ACTIVATE (includes changes in stacking order)
                Sync()
            Case &H1A, &H31E, &H320, &H2E0 'settings, DWM, colour or DPI changed
                Host.Dispatcher.BeginInvoke(New Action(AddressOf ReadPreferences))
        End Select
        Return IntPtr.Zero
    End Function

    'PointToScreen still sees the previous visual transform inside a dependency
    'property callback. Also let PCL finish assigning and freezing theme brushes.
    Private Sub AfterLayout()
        If Queued OrElse Stopped OrElse Updating Then Return
        Queued = True
        Host.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, New Action(
            Sub()
                Queued = False
                Sync()
            End Sub))
    End Sub

    Private Sub Sync()
        If Stopped OrElse Updating Then Return
        Updating = True
        Try
            'Do not leave a stationary rectangle behind the entrance/exit animations.
            If Not Enabled OrElse Not Host.IsVisible OrElse Host.WindowState = WindowState.Minimized OrElse
               Source.IsDisposed OrElse Not IsWindowVisible(Source.Handle) OrElse IsIconic(Source.Handle) OrElse
               Frame.ActualWidth < 1 OrElse Frame.ActualHeight < 1 OrElse
               (Outer.RenderTransform IsNot Nothing AndAlso Not Outer.RenderTransform.Value.IsIdentity) Then
                Reset()
                Return
            End If
            If Underlay Is Nothing Then CreateSurface()
            Dim StartPoint = Frame.PointToScreen(New Point())
            Dim EndPoint = Frame.PointToScreen(New Point(Frame.ActualWidth, Frame.ActualHeight))
            'SWP_NOACTIVATE | SWP_SHOWWINDOW | SWP_NOOWNERZORDER
            If Not SetWindowPos(Underlay.Handle, Source.Handle, CInt(StartPoint.X), CInt(StartPoint.Y),
                                CInt(EndPoint.X) - CInt(StartPoint.X), CInt(EndPoint.Y) - CInt(StartPoint.Y), &H250) Then
                Throw New Win32Exception(Marshal.GetLastWin32Error())
            End If

            'Keep the original brush for fallback, including changes from PCL's theme settings.
            Dim Home = Launch IsNot Nothing AndAlso Launch.IsLoaded
            If Tint Is Nothing OrElse Body.Background IsNot Tint OrElse Home <> AtHome Then
                If Tint Is Nothing OrElse Body.Background IsNot Tint Then Original = Body.Background
                AtHome = Home
                Tint = If(Original, Brushes.White).CloneCurrentValue()
                'Keep a stronger wash under dense lists and settings text.
                Tint.Opacity *= If(Home, 0.12, 0.55)
                Tint.Freeze()
                Body.SetCurrentValue(Panel.BackgroundProperty, Tint)
                Sidebar.SetCurrentValue(UIElement.OpacityProperty, If(Home, 0.24, 0.55))
            End If
            Edge.Visibility = Visibility.Visible
        Catch ex As Exception
            Fail(ex)
        Finally
            Updating = False
        End Try
    End Sub

    Private Sub CreateSurface()
        'WS_POPUP, WS_EX_NOREDIRECTIONBITMAP | NOACTIVATE | TOOLWINDOW | TRANSPARENT.
        'The system blurs what is underneath. No desktop capture, timer or saved images.
        Dim Options As New HwndSourceParameters("PCL Glass") With {
            .WindowStyle = Integer.MinValue, .ExtendedWindowStyle = &H82000A0,
            .Width = 1, .Height = 1}
        Underlay = New HwndSource(Options)
        Dim H = Underlay.Handle
        'Windows 11 can round the exterior. The title/body seam stays square.
        Dim Round As Integer = 2, NoBorder As Integer = -2
        DwmSetWindowAttribute(H, 33, Round, 4)
        DwmSetWindowAttribute(H, 34, NoBorder, 4)
        Dim Policy As New AccentPolicy With {.State = 3} 'ACCENT_ENABLE_BLURBEHIND
        Dim Data As New CompositionData With {.Attribute = 19, .Size = Marshal.SizeOf(Policy)}
        Data.Pointer = Marshal.AllocHGlobal(Data.Size)
        Try
            Marshal.StructureToPtr(Policy, Data.Pointer, False)
            If Not SetWindowCompositionAttribute(H, Data) Then Throw New InvalidOperationException("Windows blur unavailable")
        Finally
            Marshal.FreeHGlobal(Data.Pointer)
        End Try
    End Sub

    Private Sub Reset()
        If Underlay IsNot Nothing Then
            Underlay.Dispose()
            Underlay = Nothing
        End If
        If Tint Is Nothing Then Return
        If Body.Background Is Tint Then Body.SetCurrentValue(Panel.BackgroundProperty, Original)
        Tint = Nothing
        Sidebar.SetCurrentValue(UIElement.OpacityProperty, 0.55)
        Edge.Visibility = Visibility.Collapsed
    End Sub

    Private Sub Fail(Problem As Exception)
        Detach()
        Logger.Warn(Problem, "桌面玻璃不可用，已恢复 PCL 原背景")
    End Sub

    Private Sub Detach()
        If Stopped Then Return
        Stopped = True
        If Not Source.IsDisposed Then Source.RemoveHook(AddressOf WindowMessage)
        RemoveHandler Host.Closed, OnClose
        RemoveHandler Host.IsVisibleChanged, OnVisibility
        RemoveHandler Host.StateChanged, OnSync
        RemoveHandler Frame.SizeChanged, OnSize
        Motion.RemoveValueChanged(Outer, OnSync)
        Background.RemoveValueChanged(Body, OnSync)
        If Launch IsNot Nothing Then
            RemoveHandler Launch.Loaded, OnPage
            RemoveHandler Launch.Unloaded, OnPage
        End If
        Reset()
        Body.Children.Remove(Edge)
    End Sub

    <StructLayout(LayoutKind.Sequential)>
    Private Structure AccentPolicy
        Public State, Flags, Color, Animation As Integer
    End Structure

    <StructLayout(LayoutKind.Sequential)>
    Private Structure CompositionData
        Public Attribute As Integer
        Public Pointer As IntPtr
        Public Size As Integer
    End Structure

    Private Declare Function SetWindowCompositionAttribute Lib "user32" (Hwnd As IntPtr, ByRef Data As CompositionData) As Boolean
    Private Declare Function DwmSetWindowAttribute Lib "dwmapi" (Hwnd As IntPtr, Attribute As Integer, ByRef Value As Integer, Size As Integer) As Integer
    Private Declare Function IsWindowVisible Lib "user32" (Hwnd As IntPtr) As Boolean
    Private Declare Function IsIconic Lib "user32" (Hwnd As IntPtr) As Boolean
    Private Declare Function SetWindowPos Lib "user32" (Hwnd As IntPtr, After As IntPtr, X As Integer, Y As Integer,
                                                     Width As Integer, Height As Integer, Flags As Integer) As Boolean
End Class
