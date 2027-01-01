Imports HarmonyLib
Imports System.Runtime.CompilerServices

'Only the Mod page can mark requests for local search. The stock loader,
'result rows, install target and version picker remain in charge of all actions.
Public Module ModAddon
    Private Host As PageResource
    Private FavoriteButton As MyButton
    Private RestoreFilter As Action
    Private ReadOnly LocalRequests As New ConditionalWeakTable(Of ResourceSearcher.SearchRequest, Object)
    Private ReadOnly Metadata As New ConditionalWeakTable(Of ResourceProject, Filters)
    Private ReadOnly ProjectCache As IDictionary(Of String, ResourceProject) =
        DirectCast(AccessTools.Field(GetType(ResourceProject), "Cache").GetValue(Nothing), IDictionary(Of String, ResourceProject))

    Public Sub Install(Patches As Harmony)
        Hook(Patches, GetType(PageResource), "PageResource_Loaded", NameOf(PageOpening), True)
        Hook(Patches, GetType(PageResource), "LoaderInput", NameOf(TagRequest))
        Hook(Patches, GetType(MyResourceItem), "Setup", NameOf(AddStar))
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
            'Route only this page's tagged requests to the local file. Leave
            'ResourceSearcher.Run and all other resources' loaders unchanged.
            Dim Loader = __instance.Loader
            Dim Worker = AccessTools.Field(Loader.GetType(), "LoadDelegate")
            Dim Online = DirectCast(Worker.GetValue(Loader), Action(Of LoaderTask(Of ResourceSearcher.SearchRequest, Integer)))
            Dim SearchWorker As Action(Of LoaderTask(Of ResourceSearcher.SearchRequest, Integer)) =
                Sub(Task)
                    If LocalRequests.TryGetValue(Task.Input, Nothing) Then
                        SearchLocal(Task)
                    Else
                        Online(Task)
                    End If
                End Sub
            Worker.SetValue(Loader, SearchWorker)
            Host = __instance
            RestoreFilter = Nothing
            Dim Search = DirectCast(Host.FindName("TextSearchName"), MySearchBox)
            Dim Panel = DirectCast(Search.Parent, StackPanel)
            Dim Bar As New DockPanel()
            FavoriteButton = New MyButton With {.Name = "BtnFavorites", .Text = "我的收藏",
                .Width = 112, .Height = 36, .Margin = New Thickness(12, 0, 0, 0)}
            DockPanel.SetDock(FavoriteButton, Dock.Right)
            Bar.Children.Add(FavoriteButton)
            Panel.Children.Remove(Search)
            Bar.Children.Add(Search)
            Panel.Children.Insert(0, Bar)
            AddHandler FavoriteButton.Click, AddressOf ToggleView
        End If

        'A new search initiated by Mod management takes priority over the saved filters.
        If RestoreFilter IsNot Nothing AndAlso PageResource.TargetInstance IsNot Nothing Then
            SetOnline()
            Dim Page = __instance
            Page.Dispatcher.BeginInvoke(New Action(
                Sub()
                    'The stock search can reuse an identical request across the mode switch.
                    If Page Is Host AndAlso RestoreFilter Is Nothing AndAlso Page.Loader.Input IsNot Nothing AndAlso
                       LocalRequests.TryGetValue(Page.Loader.Input, Nothing) Then Page.RefreshResults()
                End Sub))
        End If
    End Sub

    Private Sub SetOnline()
        RestoreFilter = Nothing
        FavoriteButton.Text = "我的收藏"
        DirectCast(Host.FindName("TextSearchName"), MySearchBox).HintText = "搜索 Mod …"
    End Sub

    Private Sub ToggleView()
        Dim Search = DirectCast(Host.FindName("TextSearchName"), MySearchBox)
        Dim Groups = {"FilterVersion", "FilterLoader", "FilterTag", "FilterSource"}.
            Select(Function(key) DirectCast(Host.FindName(key), ResourceFilter)).ToArray()
        If RestoreFilter Is Nothing Then
            Dim Query = Search.Text
            Dim Checked = Groups.SelectMany(Function(group) group.Options).Where(Function(item) item.IsChecked).ToList()
            Dim Target = DirectCast(Host.FindName("FilterTarget"), ResourceFilter)
            Dim TargetName = Target.Text
            RestoreFilter =
                Sub()
                    Search.Text = Query
                    For Each Group In Groups
                        'Keep the native version and loader if the install target was changed.
                        If Target.Text <> TargetName AndAlso (Group Is Groups(0) OrElse Group Is Groups(1)) Then Continue For
                        For Each Item In Group.Options
                            Item.IsChecked = Checked.Contains(Item)
                        Next
                    Next
                End Sub
            Search.Text = ""
            Search.HintText = "搜索收藏的 Mod …"
            For Each Group In Groups
                Group.ClearSelection()
            Next
            FavoriteButton.Text = "返回在线搜索"
        Else
            RestoreFilter.Invoke()
            SetOnline()
        End If
        For Each Group In Groups
            Group.Refresh()
        Next
        Host.RefreshResults()
    End Sub

    Private Sub TagRequest(__instance As PageResource, __result As ResourceSearcher.SearchRequest)
        If __instance Is Host AndAlso RestoreFilter IsNot Nothing Then LocalRequests.Add(__result, New Object)
    End Sub

    Private Sub SearchLocal(Task As LoaderTask(Of ResourceSearcher.SearchRequest, Integer))
        Dim Input = Task.Input
        If Task.IsCanceled Then Throw New OperationCanceledException()
        Dim Storage = Input.Storage
        Storage.Results = ModFavorites.SearchFavorites(Input, ProjectCache)
        Storage.ModrinthTotal = 0
        Storage.CurseForgeTotal = 0
        Storage.ErrorMessage = If(Storage.Results.Any(), Nothing, "没有符合条件的收藏。点击 Mod 右侧的星标即可收藏。")
    End Sub

    'Setup runs on each realized row. Put the star inside the official action
    'area so the native click handler excludes it from opening the detail page.
    Private Sub AddStar(__instance As MyResourceItem, __0 As PageResource)
        If __0 Is Nothing OrElse __0.PageType <> ResourceTypes.Mod Then Return
        Dim Project = TryCast(__instance.Tag, ResourceProject)
        If Project Is Nothing Then Return
        Try
            Dim Actions = DirectCast(__instance.FindName("PanAction"), Grid)
            If Actions.Children.OfType(Of MyIconButton)().Any(Function(b) b.Name = "BtnFavorite") Then Return
            Dim Star As New MyIconButton With {.Name = "BtnFavorite", .Width = 30, .Height = 30,
                .Margin = New Thickness(6, 0, 0, 0), .VerticalAlignment = VerticalAlignment.Center}
            SetFavorite(Star, ModFavorites.Contains(Project))
            Actions.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(Actions.Width)})
            Actions.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Actions.Width = Double.NaN
            Actions.Margin = New Thickness(8, 19, 8, 19)
            Grid.SetColumn(Star, 1)
            Actions.Children.Add(Star)
            Star.RefreshAnim()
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

    Private Sub SetFavorite(Button As MyIconButton, Selected As Boolean)
        Const Star As String = "M12 1 L15.4 8 23 9.1 17.5 14.5 18.8 22 12 18.5 5.2 22 6.5 14.5 1 9.1 8.6 8 Z"
        Button.Logo = If(Selected, Star, Star & " M12 5.6 L9.9 9.8 5.3 10.5 8.7 13.8 7.9 18.4 12 16.2 16.1 18.4 15.3 13.8 18.7 10.5 14.1 9.8 Z")
        Button.ToolTip = If(Selected, "取消收藏", "收藏 Mod")
    End Sub
End Module
