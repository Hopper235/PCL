'一次回退只绑定最初选中的本地文件，不使用当前实例或“另存为”的缓存目录。
Friend Class ModRollback
    Private ReadOnly Original As FileInfo
    Private ReadOnly OriginalHash As String
    Private ReadOnly ModsFolder As String
    Public ReadOnly OriginalName As String

    Public Sub New(Entry As LocalResourceFile, Folder As String)
        Original = New FileInfo(Entry.File.FullName)
        If Not Original.Exists Then Throw New FileNotFoundException("原 Mod 已被移动或删除", Original.FullName)
        OriginalName = Original.Name
        OriginalHash = Entry.ProjectVersion?.Hash
        ModsFolder = Folder
    End Sub

    Public Sub Download(Sender As MyListItem, e As EventArgs)
        Try
            If PageInstanceMod.UpdatingInstanceModFolders.Contains(ModsFolder) Then
                Hint("该实例正在更新 Mod，请稍后再试。")
                Return
            End If
            Dim Loader = CreateLoader(DirectCast(Sender.Tag, ResourceVersion))
            PageInstanceMod.UpdatingInstanceModFolders.Add(ModsFolder)
            Try
                Loader.Start(1)
            Catch
                PageInstanceMod.UpdatingInstanceModFolders.Remove(ModsFolder)
                Throw
            End Try
            LoaderTaskbarAdd(Loader)
            Dim DownloadButton = DirectCast(FrmMain.FindName("BtnExtraDownload"), MyExtraButton)
            DownloadButton?.ShowRefresh()
            DownloadButton?.Ribble()
        Catch ex As Exception
            Logger.Error(ex, "无法开始 Mod 回退", LogBehavior.Toast)
        End Try
    End Sub

    Friend Function CreateLoader(Version As ResourceVersion) As LoaderCombo(Of Integer)
        Dim Name = Version.FileName
        If Version.ResourceType <> ResourceTypes.Mod OrElse Not Version.DownloadAvailable OrElse
            Name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 OrElse
            Not {".jar", ".zip", ".litemod"}.Contains(Path.GetExtension(Name).Lower) Then
            Throw New InvalidDataException("没有可用的 Mod 文件")
        End If
        Dim Suffix = If({".disabled", ".old"}.Contains(Original.Extension.Lower), Original.Extension, "")
        Dim Target = Path.Combine(Original.DirectoryName, Name.Replace("~", "-") & Suffix)
        '同目录暂存，避免跨盘移动。临时文件不会被游戏或 Mod 扫描器加载。
        Dim Temp = Path.Combine(Original.DirectoryName, $".pcl-{Guid.NewGuid():N}.tmp")
        Dim DownloadFile = Version.ToNetFile(Temp, ResourceVersion.DownloadReason.Update)
        Dim Steps As New List(Of LoaderBase) From {
            New LoaderDownload("下载所选版本", {DownloadFile}) With {.ProgressWeight = 6, .Block = True},
            New LoaderTask(Of Integer, Integer)("替换原 Mod",
                Sub(Task)
                    Using Archive = FileUtils.OpenZip(Temp)
                        If Not Archive.Entries.Any() Then Throw New InvalidDataException("下载的 Mod 为空")
                    End Using
                    CheckOriginal()
                    If Task.IsCanceled Then Return
                    ReplaceFile(Temp, Target)
                End Sub)
        }
        Dim Loader As New LoaderCombo(Of Integer)($"Mod 回退：{Name} ", Steps)
        AddHandler Loader.OnStateChangedUi,
            Sub(Sender, State, Previous)
                If State <> LoadState.Finished AndAlso State <> LoadState.Failed AndAlso State <> LoadState.Canceled Then Return
                PageInstanceMod.UpdatingInstanceModFolders.Remove(ModsFolder)
                LoaderStateChangedHintOnly(Sender)
                Try
                    FileUtils.Delete(Temp)
                Catch ex As Exception
                    Logger.Warn(ex, "清理回退临时文件失败")
                End Try
                If State = LoadState.Finished AndAlso PageInstanceLeft.Instance IsNot Nothing AndAlso
                    PathUtils.IsSame(PageInstanceLeft.Instance.PathIndie & "mods\", ModsFolder) Then FrmInstanceMod?.ReloadModList(True)
            End Sub
        Return Loader
    End Function

    Private Sub CheckOriginal()
        Dim Current As New FileInfo(Original.FullName)
        If Not Current.Exists OrElse Current.LastWriteTimeUtc <> Original.LastWriteTimeUtc OrElse
            (New FileChecker With {.ActualSize = Original.Length, .Hash = OriginalHash}).Check(Current.FullName) IsNot Nothing Then
            Throw New IOException("原 Mod 已被修改或移动，请刷新 Mod 列表后重新选择")
        End If
    End Sub

    Private Sub ReplaceFile(Temp As String, Target As String)
        If PathUtils.IsSame(Original.FullName, Target) Then
            File.Replace(Temp, Original.FullName, Nothing)
        Else
            'Move 不覆盖同名文件。只有新文件已就位才删除原件，原件被占用时撤销新增。
            File.Move(Temp, Target)
            Try
                File.Delete(Original.FullName)
            Catch
                File.Delete(Target)
                Throw
            End Try
        End If
    End Sub
End Class
