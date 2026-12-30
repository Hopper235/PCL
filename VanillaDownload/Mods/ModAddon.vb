Imports HarmonyLib
Imports System.Runtime.CompilerServices
Imports System.Reflection

'The stock 2.99.2.0 WPF pages own navigation, search, downloads and selection.
'Only attach the two new actions. Storage and replacement are shared with the source build.
Public Module ModAddon
    Private Host As PageResource
    Private FavoriteButton As MyButton
    Private RestoreFilter As Action
    Private ReadOnly LocalRequests As New ConditionalWeakTable(Of ResourceSearcher.SearchRequest, Object)
    Private ReadOnly Metadata As New ConditionalWeakTable(Of ResourceProject, Filters)
    Private ReadOnly ProjectCache As Dictionary(Of String, ResourceProject) =
        DirectCast(AccessTools.Field(GetType(ResourceProject), "Cache").GetValue(Nothing), Dictionary(Of String, ResourceProject))

    Public Sub Install(Patches As Harmony)
        Hook(Patches, GetType(PageResource), "PageResource_Loaded", NameOf(PageOpening), True)
        Hook(Patches, GetType(PageResource), "LoaderInput", NameOf(TagRequest))
        Hook(Patches, GetType(ResourceSearcher), "Run", NameOf(SearchLocal), True)
        Hook(Patches, GetType(PageResource), "Load_OnFinish", NameOf(RenderPage), True)
        Patches.Patch(AccessTools.Constructor(GetType(MyResourceItem)),
                      postfix:=New HarmonyMethod(GetType(ModAddon), NameOf(WatchRow)))
        Hook(Patches, GetType(MyResourceItem), "Button_MouseDown", NameOf(AllowOpen), True)
        Hook(Patches, GetType(PageInstanceMod), "RefreshBars", NameOf(SelectionChanged))
        Hook(Patches, GetType(PageDownloadResourceDetail), "UpdateFilterResult", NameOf(ShowTarget))
        Hook(Patches, GetType(PageDownloadResourceDetail), "Save_Click", NameOf(SaveVersion), True)
        Patches.Patch(AccessTools.Constructor(GetType(ResourceProject), {GetType(JObject)}),
                      postfix:=New HarmonyMethod(GetType(ModAddon), NameOf(RememberFilters)))
    End Sub

    Private Sub Hook(Patches As Harmony, Owner As Type, Method As String, Handler As String, Optional Before As Boolean = False)
        Dim Target = AccessTools.Method(Owner, Method)
        If Target Is Nothing Then Throw New MissingMethodException(Owner.Name, Method)
        Dim Callback As New HarmonyMethod(GetType(ModAddon), Handler)
        Patches.Patch(Target, prefix:=If(Before, Callback, Nothing), postfix:=If(Before, Nothing, Callback))
    End Sub

    'The stock cache retains translated labels and release groups. Keep exact source
    'categories and versions in a weak table until a project is favorited.
    Private Class Filters
        Public Categories As New List(Of String)
        Public Versions As New List(Of String)
    End Class

    Private Sub RememberFilters(__instance As ResourceProject, __0 As JObject)
        If Not __instance.Types.HasFlagF(ResourceTypes.Mod) Then Return
        Dim Data As New Filters
        If __0.ContainsKey("Tags") Then
            If Not __0.ContainsKey("Categories") Then Return
            Data.Categories = __0("Categories").Values(Of String)().ToList()
            Data.Versions = __0("Versions").Values(Of String)().ToList()
            Metadata.Add(__instance, Data)
            Return
        End If
        For Each Tag In If(__0("categories"), New JArray)
            Data.Categories.Add(If(Tag.Type = JTokenType.Object, CStr(Tag("id")), CStr(Tag)))
        Next
        If __instance.Platform = ResourcePlatforms.Modrinth Then
            Data.Versions = __instance.UnsafeGameVersions
        Else
            For Each Entry In If(__0("latestFilesIndexes"), New JArray).OfType(Of JObject)()
                Data.Versions.Add(CStr(Entry("gameVersion")))
            Next
            For Each Entry In If(__0("latestFiles"), New JArray).OfType(Of JObject)()
                Data.Versions.AddRange(If(Entry("gameVersions"), New JArray).Values(Of String)())
            Next
            Data.Versions = Data.Versions.Distinct().ToList()
        End If
        Metadata.Add(__instance, Data)
    End Sub

    Private Sub PageOpening(__instance As PageResource)
        If __instance.PageType <> ResourceTypes.Mod Then Return
        If Host IsNot __instance Then
            Host = __instance
            RestoreFilter = Nothing
            Dim Reset = DirectCast(Host.FindName("BtnSearchReset"), MyButton)
            FavoriteButton = New MyButton With {.Name = "BtnFavorites", .Text = "我的收藏",
                .MinWidth = Reset.MinWidth, .Padding = Reset.Padding, .Margin = Reset.Margin}
            Grid.SetColumn(FavoriteButton, 2)
            DirectCast(Reset.Parent, Grid).Children.Add(FavoriteButton)
            AddHandler FavoriteButton.Click, AddressOf ToggleView
        End If
        If PageResource.TargetInstance IsNot Nothing Then SetOnline()
    End Sub

    Private Sub SetOnline()
        RestoreFilter = Nothing
        DirectCast(Host.FindName("PanAlways"), MyCard).Title = "搜索 Mod"
        FavoriteButton.Text = "我的收藏"
    End Sub

    Private Sub ToggleView()
        Dim SearchName = DirectCast(Host.FindName("TextSearchName"), MyTextBox)
        Dim SearchVersion = DirectCast(Host.FindName("TextSearchVersion"), MyComboBox)
        Dim SearchSource = DirectCast(Host.FindName("ComboSearchSource"), MyComboBox)
        Dim SearchTag = DirectCast(Host.FindName("ComboSearchTag"), MyComboBox)
        Dim SearchLoader = DirectCast(Host.FindName("ComboSearchLoader"), MyComboBox)
        If RestoreFilter Is Nothing Then
            Dim Query = SearchName.Text, Game = SearchVersion.Text
            Dim Source = SearchSource.SelectedIndex, Category = SearchTag.SelectedIndex
            Dim Loader = SearchLoader.SelectedIndex
            RestoreFilter =
                Sub()
                    SearchName.Text = Query
                    SearchVersion.Text = Game
                    SearchSource.SelectedIndex = Source
                    SearchTag.SelectedIndex = Category
                    SearchLoader.SelectedIndex = Loader
                End Sub
            AccessTools.Method(GetType(PageResource), "ResetFilter").Invoke(Host, Nothing)
            DirectCast(Host.FindName("PanAlways"), MyCard).Title = "我的 Mod 收藏"
            FavoriteButton.Text = "返回在线搜索"
        Else
            RestoreFilter.Invoke()
            SetOnline()
        End If
        Host.Page = 0
        Host.Storage = New ResourceSearcher.SearchResult
        Host.Loader.Start(IsForceRestart:=True)
    End Sub

    Private Sub TagRequest(__instance As PageResource, __result As ResourceSearcher.SearchRequest)
        If __instance Is Host AndAlso RestoreFilter IsNot Nothing Then LocalRequests.Add(__result, New Object)
    End Sub

    Private Function SearchLocal(__0 As LoaderTask(Of ResourceSearcher.SearchRequest, Integer)) As Boolean
        Dim Input = __0.Input
        If Not LocalRequests.TryGetValue(Input, Nothing) Then Return True
        Input.Storage.Results = ModFavorites.SearchFavorites(Input, ProjectCache)
        Return False
    End Function

    Private Function RenderPage(__instance As PageResource) As Boolean
        If __instance IsNot Host OrElse RestoreFilter Is Nothing Then Return True
        Dim Count = Host.Storage.Results.Count
        Host.Page = Math.Min(Host.Page, Math.Max(0, Count - 1) \ PageResource.PAGE_SIZE)
        If Count > 0 Then Return True
        DirectCast(Host.FindName("PanProjects"), StackPanel).Children.Clear()
        DirectCast(Host.FindName("PanProjects"), StackPanel).Children.Add(New TextBlock With {.Text = "没有符合条件的收藏。点击 Mod 右侧的星标即可收藏。", .Margin = New Thickness(8)})
        DirectCast(Host.FindName("CardPages"), MyCard).Visibility = Visibility.Collapsed
        DirectCast(Host.FindName("HintError"), MyHint).Visibility = Visibility.Collapsed
        Return False
    End Function

    'WPF can skip Loaded on virtualized rows with only a class handler.
    'Subscribe before insertion, then check the actual parent once the row is loaded.
    Private Sub WatchRow(__instance As MyResourceItem)
        AddHandler __instance.Loaded, AddressOf AddStar
    End Sub

    Private Sub AddStar(Sender As Object, e As RoutedEventArgs)
        Dim Item = DirectCast(Sender, MyResourceItem)
        If Host Is Nothing OrElse Item.Parent IsNot Host.FindName("PanProjects") Then Return
        Dim Project = TryCast(Item.Tag, ResourceProject)
        If Project Is Nothing Then Return
        Try
            Dim Existing = Item.Children.OfType(Of MyIconButton).FirstOrDefault(Function(b) b.Name = "BtnFavorite")
            If Existing IsNot Nothing Then
                SetFavorite(Existing, ModFavorites.Contains(Project))
                Return
            End If
            Dim Star As New MyIconButton With {.Name = "BtnFavorite", .Width = 30, .Height = 30, .Margin = New Thickness(4, 0, 6, 0),
                .VerticalAlignment = VerticalAlignment.Center}
            SetFavorite(Star, ModFavorites.Contains(Project))
            Star.RefreshAnim() 'Apply the theme brush before the first animation frame.
            Grid.SetColumn(Star, Item.ColumnDefinitions.Count)
            Grid.SetRowSpan(Star, Item.RowDefinitions.Count)
            Item.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Item.Children.Add(Star)
            AddHandler Star.Click,
                Sub()
                    Try
                        Dim Data As Filters = Nothing
                        If Not Metadata.TryGetValue(Project, Data) Then Data = New Filters
                        Dim Added = ModFavorites.Toggle(Project, Data.Categories, Data.Versions)
                        SetFavorite(Star, Added)
                        Hint(If(Added, "已收藏 ", "已取消收藏 ") & Project.TranslatedName)
                        If RestoreFilter IsNot Nothing Then Host.Loader.Start(IsForceRestart:=True)
                    Catch ex As Exception
                        Logger.Error(ex, "保存 Mod 收藏失败", LogBehavior.Toast)
                    End Try
                End Sub
        Catch ex As Exception
            Logger.Warn(ex, "读取 Mod 收藏失败")
        End Try
    End Sub

    Private Function AllowOpen(__instance As MyResourceItem) As Boolean
        Return Not __instance.Children.OfType(Of MyIconButton).Any(Function(b) b.Name = "BtnFavorite" AndAlso b.IsMouseOver)
    End Function

    Private Sub SetFavorite(Button As MyIconButton, Selected As Boolean)
        Const Star As String = "M12 1 L15.4 8 23 9.1 17.5 14.5 18.8 22 12 18.5 5.2 22 6.5 14.5 1 9.1 8.6 8 Z"
        Button.Logo = If(Selected, Star, Star & " M12 5.6 L9.9 9.8 5.3 10.5 8.7 13.8 7.9 18.4 12 16.2 16.1 18.4 15.3 13.8 18.7 10.5 14.1 9.8 Z")
        Button.ToolTip = If(Selected, "取消收藏", "收藏 Mod")
    End Sub

    Private Sub SelectionChanged(__instance As PageInstanceMod)
        Dim Panel = DirectCast(DirectCast(__instance.FindName("BtnSelectUpdate"), MyIconTextButton).Parent, StackPanel)
        Dim Btn = Panel.Children.OfType(Of MyIconTextButton).FirstOrDefault(Function(b) b.Name = "BtnSelectRollback")
        If Btn Is Nothing Then
            Btn = New MyIconTextButton With {.Name = "BtnSelectRollback", .Text = "回退",
                .ToolTip = "选择其他版本，下载成功后替换当前 Mod",
                .Logo = "M10 2 L1 10 10 18 10 13 14 13 C19 13 21 16 23 21 C23 12 20 7 14 7 L10 7 Z"}
            Panel.Children.Insert(1, Btn)
            AddHandler Btn.Click, Sub() OpenRollback(__instance)
        End If
        Btn.Visibility = If(__instance.SelectedMods.Count = 1, Visibility.Visible, Visibility.Collapsed)
    End Sub

    Private Sub OpenRollback(Page As PageInstanceMod)
        If Page.SelectedMods.Count <> 1 Then Return
        Try
            Dim Entry = Page.ModItems(Page.SelectedMods.Single()).Entry
            If Entry.Project Is Nothing Then
                Hint("尚未找到这个 Mod 的在线项目，请等待联网识别完成后再试。", HintType.Red)
                Return
            End If
            Dim Instance = PageInstanceLeft.Instance
            Dim Action As New ModRollback(Entry, Instance.PathIndie & "mods\")
            FrmMain.PageChange(New FormMain.PageStackData With {.Page = FormMain.PageType.ResourceDetail,
                .Additional = {Entry.Project, New List(Of String), Instance.Version.VanillaName, Instance.Version.ModLoaders, ResourceTypes.Mod, Action}})
        Catch ex As Exception
            Logger.Error(ex, "打开 Mod 回退页面失败", LogBehavior.Toast)
        End Try
    End Sub

    'A normal detail or dependency page carries only five arguments.
    Private Function CurrentRollback() As ModRollback
        If FrmMain?.PageCurrent Is Nothing OrElse FrmMain.PageCurrent.Page <> FormMain.PageType.ResourceDetail Then Return Nothing
        Dim Args = TryCast(FrmMain.PageCurrent.Additional, Object())
        If Args Is Nothing OrElse Args.Length <> 6 OrElse CInt(Args(4)) <> CInt(ResourceTypes.Mod) Then Return Nothing
        Return TryCast(Args(5), ModRollback)
    End Function

    Private Sub ShowTarget(__instance As PageDownloadResourceDetail)
        Dim Target = CurrentRollback()
        Dim Panel = DirectCast(__instance.FindName("PanMain"), StackPanel)
        Dim Notice = Panel.Children.OfType(Of MyHint).FirstOrDefault(Function(h) h.Name = "RollbackNotice")
        If Target Is Nothing Then
            If Notice IsNot Nothing Then Panel.Children.Remove(Notice)
            Return
        End If
        If Notice Is Nothing Then
            Notice = New MyHint With {.Name = "RollbackNotice", .Margin = New Thickness(0, 0, 0, 15)}
            Panel.Children.Insert(0, Notice)
        End If
        Notice.Text = $"回退模式 · 选择版本后将自动替换 {Target.OriginalName}。请先备份存档并确认兼容性。"
    End Sub

    Private Function SaveVersion(__0 As Object, __1 As EventArgs) As Boolean
        Dim Target = CurrentRollback()
        Dim Row = TryCast(__0, MyListItem)
        If Target Is Nothing OrElse Row Is Nothing Then Return True
        Target.Download(Row, __1)
        Return False
    End Function
End Module
