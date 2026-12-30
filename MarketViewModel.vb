Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Reflection
Imports PCL

Namespace PCLHarness.Market

    ''' <summary>卡片与详情页主动作按钮的语义状态。</summary>
    Friend Enum MarketPrimaryAction
        None = 0
        Install = 1
        Update = 2
        Enable = 3
        Disable = 4
        Incompatible = 5
        Blocked = 6
        Installing = 7
    End Enum

    ''' <summary>分类标签计数（仅统计非市场自身的索引条目）。</summary>
    Friend Class MarketCounts
        Public Property Discover As Integer
        Public Property Updatable As Integer
        Public Property Installed As Integer
        Public Property Enabled As Integer
        Public Property Disabled As Integer
        Public Property Favorites As Integer
    End Class

    ''' <summary>单个插件在当前宿主环境下的完整派生视图状态。</summary>
    Friend Class MarketPluginCardState
        Public Property Entry As MarketPluginEntry
        Public Property Installed As PCL.PluginSummary
        Public Property IsSelf As Boolean
        Public Property IsOfficial As Boolean
        Public Property IsFavorite As Boolean
        Public Property IsBusy As Boolean
        Public Property IsInstalling As Boolean
        Public Property InstallProgress As Double
        Public Property HostVersion As String = ""
        Public Property CurrentApiVersion As Integer = 6
        Public Property LauncherRange As String = ""
        Public Property ApiCompatible As Boolean = True
        Public Property HostCompatible As Boolean = True
        Public Property Compatible As Boolean = True
        Public Property Installable As Boolean = True
        Public Property VersionCompare As Integer
        Public Property HasUpdate As Boolean
        Public Property CanRollback As Boolean
        Public Property PrimaryKind As MarketPrimaryAction = MarketPrimaryAction.None
        Public Property PrimaryText As String = ""
        Public Property PrimaryHighlight As Boolean
        Public Property PrimaryEnabled As Boolean
        Public Property PrimaryTooltip As String = ""
    End Class

    ''' <summary>市场页面的状态推导、计数、筛选、排序与标签汇总逻辑。</summary>
    Friend Module MarketViewModel

        Private ReadOnly PreferredTagOrder As String() = {"官方", "核心功能", "AI", "聊天", "安装", "工具", "下载", "联机"}

        ''' <summary>宿主当前提供的插件 API 版本；旧宿主缺少字段时回退到 6。</summary>
        Friend ReadOnly Property CurrentApiVersion As Integer
            Get
                Try
                    Dim Field = GetType(PCL.ModPlugin).GetField("ApiVersionUi",
                        BindingFlags.Public Or BindingFlags.Static)
                    If Field IsNot Nothing Then Return Convert.ToInt32(Field.GetValue(Nothing))
                Catch
                End Try
                Return 6
            End Get
        End Property

        ''' <summary>启动器版本；通过反射读取，避免 Const 在当前构建期被内联。</summary>
        Friend ReadOnly Property LauncherVersion As String
            Get
                Try
                    Dim Field = GetType(PCL.ModBase).GetField("VersionBaseName",
                        BindingFlags.Public Or BindingFlags.Static)
                    If Field IsNot Nothing Then
                        Dim Value = Convert.ToString(Field.GetValue(Nothing))
                        If Not String.IsNullOrWhiteSpace(Value) Then Return Value.Trim()
                    End If
                Catch
                End Try
                Return ""
            End Get
        End Property

        Friend Function BuildCardState(Entry As MarketPluginEntry,
                                       InstalledMap As Dictionary(Of String, PCL.PluginSummary),
                                       Owner As MarketPlugin,
                                       BusyIds As HashSet(Of String)) As MarketPluginCardState
            Dim Latest = Entry.Latest
            Dim Inst As PCL.PluginSummary = Nothing
            If InstalledMap IsNot Nothing Then InstalledMap.TryGetValue(Entry.Id, Inst)

            Dim SelfId As String = ""
            If Owner.Host IsNot Nothing AndAlso Owner.Host.Info IsNot Nothing Then
                SelfId = If(Owner.Host.Info.Id, "")
            End If
            Dim IsSelf = Not String.IsNullOrEmpty(SelfId) AndAlso String.Equals(Entry.Id, SelfId, StringComparison.OrdinalIgnoreCase)
            Dim IsOfficial = Entry.Tags IsNot Nothing AndAlso Entry.Tags.Any(Function(T) String.Equals(T, "官方", StringComparison.OrdinalIgnoreCase))

            Dim HostVer = LauncherVersion
            Dim ApiVer = CurrentApiVersion
            Dim Range = MarketText.FormatLauncherRange(Latest.MinLauncher, Latest.MaxLauncher)
            Dim HostOk = True
            If Range <> "" Then
                If MarketText.IsVersion(Latest.MinLauncher) AndAlso MarketText.IsVersion(HostVer) AndAlso
                   MarketText.CompareVersion(HostVer, Latest.MinLauncher) < 0 Then
                    HostOk = False
                End If
                If MarketText.IsVersion(Latest.MaxLauncher) AndAlso MarketText.IsVersion(HostVer) AndAlso
                   MarketText.CompareVersion(HostVer, Latest.MaxLauncher) > 0 Then
                    HostOk = False
                End If
            End If

            Dim ApiOk = Latest.MinApiVersion <= ApiVer
            Dim Compatible = ApiOk AndAlso HostOk
            Dim Installable = Compatible AndAlso Latest.HasHash AndAlso Latest.HasDownload
            Dim IsBusy = BusyIds IsNot Nothing AndAlso BusyIds.Contains(Entry.Id)
            Dim IsInstalling = Owner.IsInstalling(Entry.Id)
            Dim Progress = Owner.GetInstallProgress(Entry.Id)
            Dim Compare = If(Inst IsNot Nothing, MarketText.CompareVersion(Inst.Version, Latest.Version), 0)
            Dim HasUpdate = Inst IsNot Nothing AndAlso Compare < 0

            Dim State As New MarketPluginCardState With {
                .Entry = Entry,
                .Installed = Inst,
                .IsSelf = IsSelf,
                .IsOfficial = IsOfficial,
                .IsFavorite = Owner.IsFavorite(Entry.Id),
                .IsBusy = IsBusy,
                .IsInstalling = IsInstalling,
                .InstallProgress = Progress,
                .HostVersion = HostVer,
                .CurrentApiVersion = ApiVer,
                .LauncherRange = Range,
                .ApiCompatible = ApiOk,
                .HostCompatible = HostOk,
                .Compatible = Compatible,
                .Installable = Installable,
                .VersionCompare = Compare,
                .HasUpdate = HasUpdate,
                .CanRollback = Inst IsNot Nothing AndAlso Owner.CanRollback(Entry.Id)
            }

            If IsSelf Then
                State.PrimaryKind = MarketPrimaryAction.None
                State.PrimaryText = "当前插件"
                State.PrimaryEnabled = False
            ElseIf IsInstalling Then
                State.PrimaryKind = MarketPrimaryAction.Installing
                Dim Pct = CInt(Math.Round(Progress * 100))
                State.PrimaryText = If(Pct > 0, Pct.ToString() & "%", "安装中…")
                State.PrimaryEnabled = False
                State.PrimaryTooltip = "正在下载并校验安装包"
            ElseIf Inst Is Nothing Then
                If Installable Then
                    State.PrimaryKind = MarketPrimaryAction.Install
                    State.PrimaryText = "安装"
                    State.PrimaryHighlight = True
                    State.PrimaryEnabled = Not IsBusy
                    State.PrimaryTooltip = "安装 v" & Latest.Version
                ElseIf Not HostOk Then
                    State.PrimaryKind = MarketPrimaryAction.Incompatible
                    State.PrimaryText = "不兼容"
                    State.PrimaryEnabled = False
                    State.PrimaryTooltip = "当前启动器 v" & HostVer & " 不在适配范围（" & Range & "）"
                ElseIf Not ApiOk Then
                    State.PrimaryKind = MarketPrimaryAction.Incompatible
                    State.PrimaryText = "需升级宿主"
                    State.PrimaryEnabled = False
                    State.PrimaryTooltip = "需要插件 API v" & Latest.MinApiVersion.ToString() & "，当前为 v" & ApiVer.ToString()
                Else
                    State.PrimaryKind = MarketPrimaryAction.Blocked
                    State.PrimaryText = "不可安装"
                    State.PrimaryEnabled = False
                    State.PrimaryTooltip = If(Not Latest.HasHash, "索引缺少 SHA-256 校验值", "索引缺少有效下载地址")
                End If
            ElseIf HasUpdate Then
                If Installable Then
                    State.PrimaryKind = MarketPrimaryAction.Update
                    State.PrimaryText = "更新"
                    State.PrimaryHighlight = True
                    State.PrimaryEnabled = Not IsBusy
                    State.PrimaryTooltip = "从 v" & Inst.Version & " 更新到 v" & Latest.Version
                ElseIf Not Compatible Then
                    State.PrimaryKind = MarketPrimaryAction.Incompatible
                    State.PrimaryText = "新版本不兼容"
                    State.PrimaryEnabled = False
                    State.PrimaryTooltip = If(Not HostOk,
                                              "新版本需要启动器 " & Range & "（当前 v" & HostVer & "）",
                                              "新版本需要插件 API v" & Latest.MinApiVersion.ToString() & "（当前 v" & ApiVer.ToString() & "）")
                Else
                    State.PrimaryKind = MarketPrimaryAction.Blocked
                    State.PrimaryText = "不可更新"
                    State.PrimaryEnabled = False
                    State.PrimaryTooltip = If(Not Latest.HasHash, "索引缺少 SHA-256 校验值", "索引缺少有效下载地址")
                End If
            ElseIf Inst.Enabled Then
                State.PrimaryKind = MarketPrimaryAction.Disable
                State.PrimaryText = "禁用"
                State.PrimaryEnabled = Not IsBusy
                State.PrimaryTooltip = "禁用该插件"
            Else
                State.PrimaryKind = MarketPrimaryAction.Enable
                State.PrimaryText = "启用"
                State.PrimaryEnabled = Not IsBusy
                State.PrimaryTooltip = "启用并加载该插件"
            End If

            Return State
        End Function

        Friend Function ComputeCounts(Entries As List(Of MarketPluginEntry),
                                      InstalledMap As Dictionary(Of String, PCL.PluginSummary),
                                      Owner As MarketPlugin) As MarketCounts
            Dim Counts As New MarketCounts()
            If Entries Is Nothing Then Return Counts
            For Each Entry In Entries
                If Entry Is Nothing OrElse Entry.Latest Is Nothing Then Continue For
                Counts.Discover += 1
                If Owner.IsFavorite(Entry.Id) Then Counts.Favorites += 1
                Dim Inst As PCL.PluginSummary = Nothing
                If InstalledMap IsNot Nothing AndAlso InstalledMap.TryGetValue(Entry.Id, Inst) AndAlso Inst IsNot Nothing Then
                    Counts.Installed += 1
                    If Inst.Enabled Then
                        Counts.Enabled += 1
                    Else
                        Counts.Disabled += 1
                    End If
                    If MarketText.CompareVersion(Inst.Version, Entry.Latest.Version) < 0 Then
                        Counts.Updatable += 1
                    End If
                End If
            Next
            Return Counts
        End Function

        Friend Function FilterAndSort(Entries As List(Of MarketPluginEntry),
                                      InstalledMap As Dictionary(Of String, PCL.PluginSummary),
                                      Owner As MarketPlugin,
                                      Tab As String,
                                      ActiveTag As String,
                                      Keyword As String,
                                      SortMode As String) As List(Of MarketPluginEntry)
            Dim Result As New List(Of MarketPluginEntry)()
            If Entries Is Nothing Then Return Result

            Dim NormalizedTag = If(ActiveTag, "").Trim()
            Dim FilterByTag = NormalizedTag.Length > 0 AndAlso Not String.Equals(NormalizedTag, "全部", StringComparison.OrdinalIgnoreCase)

            For Each Entry In Entries
                If Entry Is Nothing OrElse Entry.Latest Is Nothing Then Continue For

                Dim Inst As PCL.PluginSummary = Nothing
                If InstalledMap IsNot Nothing Then InstalledMap.TryGetValue(Entry.Id, Inst)

                Select Case If(Tab, "discover").ToLowerInvariant()
                    Case "updatable"
                        If Inst Is Nothing OrElse MarketText.CompareVersion(Inst.Version, Entry.Latest.Version) >= 0 Then Continue For
                    Case "installed"
                        If Inst Is Nothing Then Continue For
                    Case "favorites"
                        If Not Owner.IsFavorite(Entry.Id) Then Continue For
                End Select

                If FilterByTag Then
                    If Entry.Tags Is Nothing OrElse Not Entry.Tags.Any(Function(T) String.Equals(T, NormalizedTag, StringComparison.OrdinalIgnoreCase)) Then
                        Continue For
                    End If
                End If

                If Not Entry.Matches(Keyword) Then Continue For
                Result.Add(Entry)
            Next

            Select Case If(SortMode, "featured").ToLowerInvariant()
                Case "updated"
                    Result.Sort(
                        Function(A, B)
                            Dim DateA = ParseSortDate(A.Latest.PublishedAt)
                            Dim DateB = ParseSortDate(B.Latest.PublishedAt)
                            If DateA <> DateB Then Return DateB.CompareTo(DateA)
                            Return String.Compare(A.DisplayName, B.DisplayName, StringComparison.OrdinalIgnoreCase)
                        End Function)
                Case "name"
                    Result.Sort(Function(A, B) String.Compare(A.DisplayName, B.DisplayName, StringComparison.OrdinalIgnoreCase))
                Case Else
                    Result.Sort(
                        Function(A, B)
                            If A.Featured <> B.Featured Then Return If(A.Featured, -1, 1)
                            Return String.Compare(A.DisplayName, B.DisplayName, StringComparison.OrdinalIgnoreCase)
                        End Function)
            End Select

            Return Result
        End Function

        Friend Function CollectTags(Entries As List(Of MarketPluginEntry)) As List(Of String)
            Dim Freq As New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            Dim Canonical As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            If Entries IsNot Nothing Then
                For Each Entry In Entries
                    If Entry Is Nothing OrElse Entry.Tags Is Nothing Then Continue For
                    For Each Raw In Entry.Tags
                        Dim Tag = If(Raw, "").Trim()
                        If Tag.Length = 0 Then Continue For
                        If Not Canonical.ContainsKey(Tag) Then Canonical(Tag) = Tag
                        If Freq.ContainsKey(Tag) Then
                            Freq(Tag) += 1
                        Else
                            Freq(Tag) = 1
                        End If
                    Next
                Next
            End If

            Dim Tags = Canonical.Values.ToList()
            Tags.Sort(
                Function(A, B)
                    Dim IdxA = Array.FindIndex(PreferredTagOrder, Function(X) String.Equals(X, A, StringComparison.OrdinalIgnoreCase))
                    Dim IdxB = Array.FindIndex(PreferredTagOrder, Function(X) String.Equals(X, B, StringComparison.OrdinalIgnoreCase))
                    If IdxA >= 0 AndAlso IdxB >= 0 Then Return IdxA.CompareTo(IdxB)
                    If IdxA >= 0 Then Return -1
                    If IdxB >= 0 Then Return 1
                    Dim Diff = Freq(B).CompareTo(Freq(A))
                    If Diff <> 0 Then Return Diff
                    Return String.Compare(A, B, StringComparison.OrdinalIgnoreCase)
                End Function)
            Return Tags
        End Function

        ''' <summary>
        ''' 精选顶部筛选条显示的快捷标签：过滤只命中单个插件的标签，并去除匹配插件集合完全重复的别名标签。
        ''' </summary>
        Friend Function CollectQuickTags(Entries As List(Of MarketPluginEntry), Optional MaxCount As Integer = 5) As List(Of String)
            Dim Result As New List(Of String)()
            If Entries Is Nothing OrElse Entries.Count = 0 OrElse MaxCount <= 0 Then Return Result

            Dim TagIds As New Dictionary(Of String, HashSet(Of String))(StringComparer.OrdinalIgnoreCase)
            Dim Canonical As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase)
            For Each Entry In Entries
                If Entry Is Nothing OrElse Entry.Tags Is Nothing OrElse String.IsNullOrEmpty(Entry.Id) Then Continue For
                For Each Raw In Entry.Tags
                    Dim Tag = If(Raw, "").Trim()
                    If Tag.Length = 0 Then Continue For
                    If Not Canonical.ContainsKey(Tag) Then Canonical(Tag) = Tag
                    Dim SetIds As HashSet(Of String) = Nothing
                    If Not TagIds.TryGetValue(Tag, SetIds) Then
                        SetIds = New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
                        TagIds(Tag) = SetIds
                    End If
                    SetIds.Add(Entry.Id)
                Next
            Next

            Dim Candidates = Canonical.Values.ToList()
            Candidates.Sort(
                Function(A, B)
                    Dim IdxA = Array.FindIndex(PreferredTagOrder, Function(X) String.Equals(X, A, StringComparison.OrdinalIgnoreCase))
                    Dim IdxB = Array.FindIndex(PreferredTagOrder, Function(X) String.Equals(X, B, StringComparison.OrdinalIgnoreCase))
                    If IdxA >= 0 AndAlso IdxB >= 0 Then Return IdxA.CompareTo(IdxB)
                    If IdxA >= 0 Then Return -1
                    If IdxB >= 0 Then Return 1
                    Dim Diff = TagIds(B).Count.CompareTo(TagIds(A).Count)
                    If Diff <> 0 Then Return Diff
                    Return String.Compare(A, B, StringComparison.OrdinalIgnoreCase)
                End Function)

            Dim SeenSignatures As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim RequireMulti = Entries.Count >= 2
            For Each Tag In Candidates
                Dim Ids = TagIds(Tag)
                If RequireMulti AndAlso Ids.Count < 2 Then Continue For
                Dim Sig = String.Join("|", Ids.OrderBy(Function(X) X, StringComparer.OrdinalIgnoreCase).ToArray())
                If Not SeenSignatures.Add(Sig) Then Continue For
                Result.Add(Tag)
                If Result.Count >= MaxCount Then Exit For
            Next
            Return Result
        End Function

        Private Function ParseSortDate(Value As String) As DateTime
            If String.IsNullOrWhiteSpace(Value) Then Return DateTime.MinValue
            Dim Parsed As DateTime
            If DateTime.TryParse(Value, Globalization.CultureInfo.InvariantCulture,
                                 Globalization.DateTimeStyles.AdjustToUniversal Or Globalization.DateTimeStyles.AssumeUniversal,
                                 Parsed) Then
                Return Parsed
            End If
            Return DateTime.MinValue
        End Function

    End Module

End Namespace
