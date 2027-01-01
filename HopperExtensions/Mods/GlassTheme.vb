Imports HarmonyLib
Imports System.Windows.Data
Imports System.Windows.Media

'Paint the existing WPF surfaces. Leave the host's theme resources, image
'sources, input handlers and animation targets (solid brushes) intact.
Public Module GlassTheme
    Private ReadOnly Applied As DependencyProperty =
        DependencyProperty.RegisterAttached("Applied", GetType(Boolean), GetType(GlassTheme), New PropertyMetadata(False))

    Public Sub Install(Patches As Harmony)
        For Each ControlType In {GetType(MyTextBox), GetType(MyComboBox)}
            Patches.Patch(AccessTools.DeclaredMethod(ControlType, "OnApplyTemplate"),
                          postfix:=New HarmonyMethod(GetType(GlassTheme), NameOf(FieldReady)))
        Next
        For Each ControlType In {GetType(FormMain), GetType(MyCard), GetType(MyButton),
                                 GetType(PageLoginMsSkin), GetType(PageLoginAuthSkin), GetType(PageLoginNideSkin),
                                 GetType(MyRadioButton), GetType(MyIconTextButton), GetType(MyListItem)}
            EventManager.RegisterClassHandler(ControlType, FrameworkElement.LoadedEvent, New RoutedEventHandler(AddressOf Loaded))
        Next
    End Sub

    Private Sub Loaded(Sender As Object, e As RoutedEventArgs)
        Dim Element = DirectCast(Sender, FrameworkElement)
        If SystemParameters.HighContrast OrElse CBool(Element.GetValue(Applied)) Then Return
        Try
            Element.SetValue(Applied, True)
            If TypeOf Element Is FormMain Then
                'The original title, sidebar and optional wallpaper remain underneath.
                For Each Key In {"PanTitle", "PanLeft"}
                    Dim Panel = TryCast(Element.FindName(Key), Grid)
                    If Panel Is Nothing Then Continue For
                    Dim Film As New Border With {.IsHitTestVisible = False, .Background = Finish,
                        .BorderBrush = Rim, .BorderThickness = New Thickness(0, 1, 0, 1)}
                    'Place the reflection above the background, below text and controls.
                    Panel.Children.Insert(If(Key = "PanLeft", Panel.Children.Count, Math.Min(1, Panel.Children.Count)), Film)
                    FollowPointer(Panel, Film)
                Next
                Dim Sidebar = TryCast(Element.FindName("RectLeftBorder"), FrameworkElement)
                If Sidebar IsNot Nothing Then Sidebar.SetCurrentValue(UIElement.OpacityProperty, 0.55)
                WindowBackdrop.Attach(DirectCast(Element, Window))
            ElseIf TypeOf Element Is PageLoginMsSkin OrElse TypeOf Element Is PageLoginAuthSkin OrElse TypeOf Element Is PageLoginNideSkin Then
                'A diffused light outline keeps dark account labels legible without sampling the desktop.
                For Each Key In {"TextName", "TextEmail"}
                    Dim Label = TryCast(Element.FindName(Key), TextBlock)
                    If Label IsNot Nothing AndAlso Label.Effect Is Nothing Then
                        Label.Effect = New Effects.DropShadowEffect With {
                            .Color = Colors.White, .ShadowDepth = 0, .BlurRadius = 4, .Opacity = 0.95}
                    End If
                Next
            ElseIf TypeOf Element Is MyCard Then
                Dim Card = DirectCast(Element, MyCard)
                Dim Back = Card.Children.OfType(Of Border)().FirstOrDefault()
                If Back Is Nothing OrElse Back.Child IsNot Nothing Then Return
                Card.CornerRadius = New CornerRadius(17)
                Card.MainShadow.ShadowRadius = 6
                Card.MainShadow.Margin = New Thickness(-6, -5, -6, -8)
                Back.BorderBrush = Rim
                Back.BorderThickness = New Thickness(1.25)
                Back.Background = Frost
                FollowPointer(Card, Back)
            ElseIf TypeOf Element Is MyButton Then
                Dim Button = DirectCast(Element, MyButton)
                Dim Face = TryCast(Button.FindName("PanFore"), Border)
                If Face IsNot Nothing Then Cover(Face, Button)
            ElseIf TypeOf Element Is MyListItem Then
                Dim Item = DirectCast(Element, MyListItem)
                If Item.Type <> MyListItem.CheckType.RadioBox OrElse Item.IsScaleAnimationEnabled Then Return
                Dim Selection As New Border With {.CornerRadius = New CornerRadius(16), .IsHitTestVisible = False,
                    .Margin = New Thickness(5, 1, 7, 1), .BorderBrush = Rim, .BorderThickness = New Thickness(1),
                    .Child = New Border With {.Background = Finish, .CornerRadius = New CornerRadius(15)}}
                Selection.SetResourceReference(Border.BackgroundProperty, "ColorBrush6")
                Grid.SetColumnSpan(Selection, Item.ColumnDefinitions.Count)
                Grid.SetRowSpan(Selection, Item.RowDefinitions.Count)
                Panel.SetZIndex(Selection, -2)
                Item.Children.Add(Selection)
                Dim Refresh As Action = Sub() Selection.Visibility = If(Item.Checked, Visibility.Visible, Visibility.Collapsed)
                AddHandler Item.Changed, Sub() Item.Dispatcher.BeginInvoke(Refresh)
                Refresh()
            Else
                Cover(DirectCast(Element, Border), Nothing)
            End If
        Catch ex As Exception
            Logger.Warn(ex, "无法应用玻璃外观：" & Element.GetType().Name)
        End Try
    End Sub

    'Template parts are recreated on template changes. Do not style the
    'embedded editor of an editable combo a second time.
    Private Sub FieldReady(__instance As Control)
        If SystemParameters.HighContrast OrElse TypeOf __instance.TemplatedParent Is MyComboBox Then Return
        Try
            Dim Frame = TryCast(__instance.Template?.FindName("border", __instance), Border)
            If Frame Is Nothing OrElse Frame.BorderThickness.Left = 0 Then Return
            Frame.CornerRadius = New CornerRadius(10)
            'Keep the original foreground/border validation and focus indicators.
            Frame.Background = FieldFill
        Catch ex As Exception
            Logger.Warn(ex, "无法应用输入框玻璃外观")
        End Try
    End Sub

    Private Function Gradient(Angle As Double, ParamArray Stops() As String) As LinearGradientBrush
        Dim Brush As New LinearGradientBrush With {.StartPoint = New Point(0, 0), .EndPoint = New Point(Angle, 1)}
        For i = 0 To Stops.Length - 1
            Brush.GradientStops.Add(New GradientStop(DirectCast(ColorConverter.ConvertFromString(Stops(i)), Color), i / (Stops.Length - 1)))
        Next
        Brush.Freeze()
        Return Brush
    End Function

    Private ReadOnly Frost As LinearGradientBrush = Gradient(0, "#DBFFFFFF", "#A6F9FDFF", "#8CF3FAFF", "#B5F1F8FF", "#DBFFFFFF")
    Private ReadOnly FieldFill As LinearGradientBrush = Gradient(0, "#86FFFFFF", "#CCFFFFFF", "#B3FFFFFF")
    Private ReadOnly Rim As LinearGradientBrush = Gradient(0.7, "#FFFFFFFF", "#BAFFFFFF", "#427092B0", "#FEFFFFFF")
    Private ReadOnly Finish As LinearGradientBrush = Gradient(0, "#5CFFFFFF", "#14FFFFFF", "#03FFFFFF", "#04FFFFFF", "#07FFFFFF", "#0D376FB3", "#30FFFFFF")

    'A moving reflection on a solid background uses only vector brushes.
    'No capture of the desktop, bitmap texture or per-frame render loop.
    Private Sub FollowPointer(Host As FrameworkElement, Surface As Border)
        Dim Base = Surface.Background
        Dim Light As New RadialGradientBrush(Color.FromArgb(68, 255, 255, 255), Colors.Transparent) With {
            .RadiusX = 0.38, .RadiusY = 0.82, .Center = New Point(0.25, 0), .GradientOrigin = New Point(0.25, 0)}
        Dim Shape As New RectangleGeometry(New Rect(0, 0, 1, 1))
        Dim Layers As New DrawingGroup
        Layers.Children.Add(New GeometryDrawing(Base, Nothing, Shape))
        Layers.Children.Add(New GeometryDrawing(Light, Nothing, Shape))
        Surface.Background = New DrawingBrush(Layers)
        AddHandler Host.MouseMove,
            Sub(Sender, Args)
                If Not SystemParameters.ClientAreaAnimation OrElse Host.ActualWidth < 1 Then Return
                Dim X = Args.GetPosition(Host).X / Host.ActualWidth
                If Math.Abs(X - Light.Center.X) < 0.012 Then Return
                Light.Center = New Point(X, 0)
                Light.GradientOrigin = Light.Center
            End Sub
    End Sub

    Private Sub Cover(Host As Border, Button As MyButton)
        Dim Content = Host.Child
        If Content Is Nothing OrElse TypeOf Content Is GlassFace Then Return
        Dim Surface As New GlassFace(Host, Button)
        Host.Child = Nothing
        Surface.Child = Content
        Host.Child = Surface
        If Button IsNot Nothing Then
            Dim Resize As Action = Sub() Host.CornerRadius = New CornerRadius(Math.Min(Host.ActualWidth, Host.ActualHeight) / 2)
            AddHandler Host.SizeChanged, Sub() Resize()
            Resize()
            Dim Label = TryCast(Content, TextBlock)
            If Label Is Nothing Then Return
            'The stock label gets its text color from Parent.BorderBrush.
            Surface.SetBinding(Border.BorderBrushProperty, New Binding("BorderBrush") With {.Source = Host})
            If Button.ColorType = MyButton.ColorState.Highlight Then
                Dim Caption As TextBlock = Nothing
                If Button.Name = "BtnLaunch" AndAlso TypeOf Button.Parent Is Grid Then
                    Caption = DirectCast(Button.Parent, Grid).Children.OfType(Of TextBlock)().FirstOrDefault(Function(t) t.Name = "LabVersion")
                End If
                Dim Refresh As Action =
                    Sub()
                        Label.Foreground = If(Button.IsEnabled, Brushes.White, SystemColors.GrayTextBrush)
                        If Caption IsNot Nothing Then Caption.Foreground = Label.Foreground
                        Surface.InvalidateVisual()
                    End Sub
                AddHandler Button.IsEnabledChanged, Sub() Refresh()
                Refresh()
            End If
        End If
    End Sub

    'A border with zero thickness/padding passes the original measure and
    'arrange constraints through. The native press transform moves the face
    'and the label together. Only the background is painted, never an icon.
    Private Class GlassFace
        Inherits Border
        Private ReadOnly Host As Border
        Private ReadOnly Button As MyButton
        Private ReadOnly Light As New RadialGradientBrush(Color.FromArgb(96, 255, 255, 255), Colors.Transparent) With {
            .Center = New Point(0.28, 0), .GradientOrigin = New Point(0.28, 0), .RadiusX = 0.55, .RadiusY = 0.52}
        Private Shared ReadOnly Highlight As New Pen(Gradient(0, "#8AFFFFFF", "#00FFFFFF", "#00FFFFFF", "#44FFFFFF"), 1.5)
        Private Shared ReadOnly EdgePen As New Pen(Rim, 1.3)
        Private Shared ReadOnly Shadow As New SolidColorBrush(Color.FromArgb(34, 39, 81, 134))

        Public Sub New(Panel As Border, Owner As MyButton)
            Host = Panel
            Button = Owner
            'Leave hit testing to the original border, including on the padded area.
            IsHitTestVisible = False
            SetResourceReference(AccentProperty, "ColorBrush2")
            If Owner Is Nothing Then
                'Repaint when PCL animates a tab change, including keyboard navigation.
                SetBinding(BackgroundProperty, New Binding("Background") With {.Source = Panel})
            End If
            AddHandler Host.SizeChanged, Sub() InvalidateVisual()
            AddHandler Host.MouseEnter, Sub() InvalidateVisual()
            AddHandler Host.MouseLeave, Sub() InvalidateVisual()
            AddHandler Host.MouseMove,
                Sub(Sender, Args)
                    If Host.ActualWidth < 1 OrElse Not SystemParameters.ClientAreaAnimation Then Return
                    Dim X = Args.GetPosition(Host).X / Host.ActualWidth
                    Light.Center = New Point(X, 0)
                    Light.GradientOrigin = Light.Center
                End Sub
        End Sub

        Private Shared ReadOnly AccentProperty As DependencyProperty =
            DependencyProperty.Register("Accent", GetType(Brush), GetType(GlassFace),
                New FrameworkPropertyMetadata(Brushes.SteelBlue, FrameworkPropertyMetadataOptions.AffectsRender))

        Protected Overrides Sub OnRender(Dc As DrawingContext)
            Dim Offset = Host.Padding
            Dim Edge = Host.BorderThickness
            Dim Box As New Rect(-Offset.Left - Edge.Left, -Offset.Top - Edge.Top, Host.ActualWidth, Host.ActualHeight)
            If Box.Width < 3 OrElse Box.Height < 3 Then Return
            Dim Radius = Math.Min(Box.Width, Box.Height) / 2
            'Resource rows draw a separate icon and label in the native button's accent colour.
            Dim Primary = Button IsNot Nothing AndAlso Button.Name <> "BtnAction" AndAlso
                Button.ColorType = MyButton.ColorState.Highlight AndAlso Button.IsEnabled
            Dim Fill As Brush = Nothing
            If Primary Then
                Fill = DirectCast(GetValue(AccentProperty), Brush)
            ElseIf Button IsNot Nothing AndAlso Not Host.IsMouseOver Then
                Fill = FieldFill
            ElseIf TypeOf Host Is MyRadioButton AndAlso Not DirectCast(Host, MyRadioButton).Checked AndAlso Not Host.IsMouseOver Then
                Return
            End If
            If Button IsNot Nothing Then
                Dim Shade = Box
                Shade.Offset(0, 1.3)
                Dc.DrawRoundedRectangle(Shadow, Nothing, Shade, Radius, Radius)
            End If
            Dc.DrawRoundedRectangle(Fill, Nothing, Box, Radius, Radius)
            Dc.DrawRoundedRectangle(Finish, Nothing, Box, Radius, Radius)
            Dc.DrawRoundedRectangle(Light, Nothing, Box, Radius, Radius)
            Box.Inflate(-0.65, -0.65)
            Dc.DrawRoundedRectangle(Nothing, EdgePen, Box, Radius, Radius)
            If Box.Height > 8 AndAlso Box.Width > 8 Then
                Box.Inflate(-1.4, -1.4)
                Dc.DrawRoundedRectangle(Nothing, Highlight, Box, Radius, Radius)
            End If
        End Sub
    End Class
End Module
