Friend Module ModFavorites

    Private ReadOnly StorePath As String = Paths.Base & "PCL\ModFavorites.json"
    Private ReadOnly Gate As New Object
    Private Favorites As JObject

    '键包含平台，避免不同平台的同名工程或同一 ID 相互覆盖。
    Private Function Key(Project As ResourceProject) As String
        Return $"{Project.Platform}:{Project.Id}"
    End Function

    Private Function ReadStore() As JObject
        If Favorites Is Nothing Then
            Favorites = If(File.Exists(StorePath), JObject.Parse(File.ReadAllText(StorePath)), New JObject)
        End If
        Return Favorites
    End Function

    Public Function Contains(Project As ResourceProject) As Boolean
        SyncLock Gate
            Return ReadStore().ContainsKey(Key(Project))
        End SyncLock
    End Function

    Public Function Toggle(Project As ResourceProject, Categories As List(Of String), Versions As List(Of String)) As Boolean
        SyncLock Gate
            Dim Updated = DirectCast(ReadStore().DeepClone(), JObject)
            Dim Added = Not Updated.Remove(Key(Project))
            If Added Then
                Dim Data = Project.ToJson()
                Data("Categories") = New JArray(Categories)
                Data("Versions") = New JArray(If(Versions, New List(Of String)))
                Updated(Key(Project)) = Data
            End If
            '写入成功后才改变内存状态。损坏或不可写的收藏文件不会被当成空列表覆盖。
            FileUtils.WriteAtomic(StorePath, Updated.ToString(Formatting.None))
            Favorites = Updated
            Return Added
        End SyncLock
    End Function

    Public Function SearchFavorites(Request As ResourceSearcher.SearchRequest,
                                    ProjectCache As IDictionary(Of String, ResourceProject)) As List(Of ResourceProject)
        Dim Snapshot As JObject
        SyncLock Gate
            Snapshot = ReadStore()
        End SyncLock
        Dim Results As New List(Of ResourceProject)
        Dim Query = If(Request.SearchText, "").Trim()
        For Each Entry In Snapshot.Properties().Reverse()
            Dim Data = DirectCast(Entry.Value, JObject)
            Dim Platform = CType(CInt(Data("Platform")), ResourcePlatforms)
            If Not Request.Sources.HasFlagF(Platform) Then Continue For
            If Request.Tags.Any Then
                Dim Categories = If(Platform = ResourcePlatforms.CurseForge, Request.CurseForgeTags, Request.ModrinthTags)
                If Not Categories.Intersect(If(Data("Categories"), New JArray).Values(Of String)()).Any Then Continue For
            End If
            If Request.GameVersions.Any AndAlso Not Request.GameVersions.Intersect(If(Data("Versions"), New JArray).Values(Of String)()).Any Then Continue For
            Dim Project As ResourceProject = Nothing
            If Not ProjectCache.TryGetValue(CStr(Data("Id")), Project) OrElse Project.Platform <> Platform Then Project = New ResourceProject(Data)
            If Request.ModLoaders <> ModLoaders.None AndAlso (Request.ModLoaders And Project.ModLoaders) = ModLoaders.None Then Continue For
            If Query <> "" AndAlso Not $"{Project.RawName} {Project.TranslatedName} {Project.Slug} {Project.Id}".ContainsIgnoreCase(Query) Then Continue For
            Results.Add(Project)
        Next
        Return Results
    End Function
End Module
