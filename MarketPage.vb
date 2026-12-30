Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports PCL

Namespace PCLHarness.Market

    ''' <summary>插件市场主页面（A+B 结构）：自适应卡片列表 + 页内独立详情视图。</summary>
    Friend Class MarketPage
        Inherits UserControl

        Private Const Space As String = " · "
        Private Const GridBreakpoint As Double = 820
        Private Const CompactDetailBreakpoint As Double = 680

        Private ReadOnly Owner As MarketPlugin
        Private ReadOnly Root As StackPanel
        Private ReadOnly ListViewPanel As StackPanel
        Private ReadOnly DetailViewHost As ContentControl
        Private ReadOnly BannersPanel As StackPanel
        Private ReadOnly TabsPanel As StackPanel
        Private ReadOnly TagsPanel As WrapPanel
        Private ReadOnly StatusText As TextBlock
        Private ReadOnly SearchBox As MyTextBox
        Private ReadOnly SortBox As MyComboBox
        Private ReadOnly RefreshButton As MyButton
        Private ReadOnly CardsHost As ContentControl
        Private ReadOnly FooterText As TextBlock

        Private ReadOnly BusyIds As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly ProgressBars As New Dictionary(Of String, ProgressBar)(StringComparer.OrdinalIgnoreCase)
        Private ReadOnly ProgressLabels As New Dictionary(Of String, TextBlock)(StringComparer.OrdinalIgnoreCase)
        Private SelfBar As ProgressBar

        Private _tab As String = "discover"
        Private _tag As String = ""
        Private _sort As String = "featured"
        Private _keyword As String = ""
        Private _detailId As String = ""
        Private _isGrid As Boolean = True
        Private _isCompactDetail As Boolean = False
        Private _alive As Boolean = True
        Private _subscribed As Boolean

        Public Sub New(MarketOwner As MarketPlugin)
            Owner = MarketOwner
            Root = New StackPanel With {.Margin = New Thickness(22, 16, 22, 28)}
            Content = Root

            ' ---------- 列表视图 ----------
            ListViewPanel = New StackPanel()
            Root.Children.Add(ListViewPanel)

            BannersPanel = New StackPanel()
            ListViewPanel.Children.Add(BannersPanel)

            ' ---------- 统一紧凑控制卡（取消重复超大页首标题） ----------
            Dim ControlCard As New MyCard With {.Margin = New Thickness(0, 0, 0, 12)}
            Dim ControlStack As New StackPanel With {.Margin = New Thickness(14, 12, 14, 10)}
            ControlCard.Children.Add(ControlStack)

            Dim Row1 As New Grid()
            Row1.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Row1.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

            TabsPanel = New StackPanel With {
                .Orientation = Orientation.Horizontal,
                .VerticalAlignment = VerticalAlignment.Center
            }
            Grid.SetColumn(TabsPanel, 0)
            Row1.Children.Add(TabsPanel)

            Dim ToolsPanel As New StackPanel With {
                .Orientation = Orientation.Horizontal,
                .VerticalAlignment = VerticalAlignment.Center,
                .Margin = New Thickness(10, 0, 0, 0)
            }
            Grid.SetColumn(ToolsPanel, 1)
            Row1.Children.Add(ToolsPanel)

            SearchBox = New MyTextBox With {
                .Width = 200,
                .Height = 30,
                .FontSize = 12,
                .CornerRadius = New CornerRadius(6),
                .VerticalContentAlignment = VerticalAlignment.Center,
                .Margin = New Thickness(0, 0, 8, 0),
                .HintText = "搜索名称、作者、标签"
            }
            AddHandler SearchBox.TextChanged,
                Sub(Sender As Object, E As TextChangedEventArgs)
                    _keyword = If(SearchBox.Text, "").Trim()
                    RenderListCards()
                End Sub
            ToolsPanel.Children.Add(SearchBox)

            SortBox = New MyComboBox With {
                .Width = 102,
                .Height = 30,
                .FontSize = 12,
                .VerticalContentAlignment = VerticalAlignment.Center,
                .Margin = New Thickness(0, 0, 8, 0)
            }
            SortBox.Items.Add(New MyComboBoxItem With {.Content = "精选优先", .Tag = "featured"})
            SortBox.Items.Add(New MyComboBoxItem With {.Content = "最近更新", .Tag = "updated"})
            SortBox.Items.Add(New MyComboBoxItem With {.Content = "名称排序", .Tag = "name"})
            SortBox.SelectedIndex = 0
            AddHandler SortBox.SelectionChanged,
                Sub(Sender As Object, E As SelectionChangedEventArgs)
                    Dim Selected = TryCast(SortBox.SelectedItem, MyComboBoxItem)
                    If Selected IsNot Nothing AndAlso Selected.Tag IsNot Nothing Then
                        _sort = Convert.ToString(Selected.Tag)
                        RenderListCards()
                    End If
                End Sub
            ToolsPanel.Children.Add(SortBox)

            RefreshButton = MarketUiKit.MakeRefreshIconButton("刷新索引",
                Sub()
                    Owner.FetchAsync(True)
                End Sub)
            ToolsPanel.Children.Add(RefreshButton)

            ControlStack.Children.Add(Row1)

            Dim Divider As New Border With {
                .Height = 1,
                .Margin = New Thickness(0, 10, 0, 8),
                .Opacity = 0.65
            }
            Divider.SetResourceReference(Border.BackgroundProperty, "ColorBrush6")
            ControlStack.Children.Add(Divider)

            Dim Row2 As New Grid()
            Row2.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Row2.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

            TagsPanel = New WrapPanel With {.VerticalAlignment = VerticalAlignment.Center}
            Grid.SetColumn(TagsPanel, 0)
            Row2.Children.Add(TagsPanel)

            StatusText = MarketUiKit.MakeText("", 11, "ColorBrushGray3", Nothing, False)
            StatusText.VerticalAlignment = VerticalAlignment.Center
            StatusText.Margin = New Thickness(10, 0, 0, 4)
            Grid.SetColumn(StatusText, 1)
            Row2.Children.Add(StatusText)

            ControlStack.Children.Add(Row2)
            ListViewPanel.Children.Add(ControlCard)

            CardsHost = New ContentControl()
            ListViewPanel.Children.Add(CardsHost)

            FooterText = MarketUiKit.MakeText("索引由社区维护。安装包会校验 SHA-256；启用插件等于运行它的代码，请只启用你信任的来源。", 11, "ColorBrushGray3")
            FooterText.Margin = New Thickness(2, 16, 2, 0)
            ListViewPanel.Children.Add(FooterText)

            ' ---------- 独立详情视图（方案 B） ----------
            DetailViewHost = New ContentControl With {.Visibility = Visibility.Collapsed}
            Root.Children.Add(DetailViewHost)

            ' ---------- 订阅与生命周期 ----------
            AddHandler Owner.Changed, AddressOf OnOwnerChanged
            AddHandler Owner.ProgressChanged, AddressOf OnOwnerProgress
            _subscribed = True
            AddHandler Me.Loaded,
                Sub(Sender As Object, E As RoutedEventArgs)
                    _alive = True
                    If Not _subscribed Then
                        AddHandler Owner.Changed, AddressOf OnOwnerChanged
                        AddHandler Owner.ProgressChanged, AddressOf OnOwnerProgress
                        _subscribed = True
                    End If
                    UpdateResponsiveFlags(False)
                    RenderAll()
                End Sub
            AddHandler Me.Unloaded,
                Sub(Sender As Object, E As RoutedEventArgs)
                    _alive = False
                    If _subscribed Then
                        RemoveHandler Owner.Changed, AddressOf OnOwnerChanged
                        RemoveHandler Owner.ProgressChanged, AddressOf OnOwnerProgress
                        _subscribed = False
                    End If
                End Sub
            AddHandler Me.SizeChanged,
                Sub(Sender As Object, E As SizeChangedEventArgs)
                    If _alive Then UpdateResponsiveFlags(True)
                End Sub

            RenderAll()
        End Sub

        Private Sub UpdateResponsiveFlags(RenderOnChange As Boolean)
            If ActualWidth <= 0 Then Return
            Dim NewGrid = ActualWidth >= GridBreakpoint
            Dim NewCompactDetail = ActualWidth < CompactDetailBreakpoint
            Dim Changed = (NewGrid <> _isGrid) OrElse (NewCompactDetail <> _isCompactDetail)
            _isGrid = NewGrid
            _isCompactDetail = NewCompactDetail
            If Changed AndAlso RenderOnChange Then
                If String.IsNullOrEmpty(_detailId) Then
                    RenderListCards()
                Else
                    RenderDetail()
                End If
            End If
        End Sub

        Private Sub OnOwnerChanged(Sender As Object, E As EventArgs)
            If Not _alive Then Return
            RenderAll()
        End Sub

        Private Sub OnOwnerProgress(Sender As Object, E As EventArgs)
            If Not _alive Then Return
            For Each Pair In ProgressBars
                Dim Pct = CInt(Math.Round(Owner.GetInstallProgress(Pair.Key) * 100))
                Pair.Value.Value = Pct
                Dim Label As TextBlock = Nothing
                If ProgressLabels.TryGetValue(Pair.Key, Label) AndAlso Label IsNot Nothing Then
                    Label.Text = Pct.ToString() & "%"
                End If
            Next
            If SelfBar IsNot Nothing Then
                SelfBar.Value = Math.Round(Owner.SelfProgress * 100)
            End If
        End Sub

        Private Sub RenderAll()
            If Not _alive Then Return
            ProgressBars.Clear()
            ProgressLabels.Clear()
            SelfBar = Nothing

            If String.IsNullOrEmpty(_detailId) Then
                DetailViewHost.Visibility = Visibility.Collapsed
                DetailViewHost.Content = Nothing
                ListViewPanel.Visibility = Visibility.Visible
                RenderBanners()
                RenderControlBar()
                RenderListCards()
            Else
                ListViewPanel.Visibility = Visibility.Collapsed
                DetailViewHost.Visibility = Visibility.Visible
                RenderDetail()
            End If
        End Sub

        ' ==================== 数据获取辅助 ====================

        Private Function GetSelfId() As String
            If Owner.Host Is Nothing OrElse Owner.Host.Info Is Nothing Then Return ""
            Return If(Owner.Host.Info.Id, "")
        End Function

        Private Function IsSameId(A As String, B As String) As Boolean
            Return Not String.IsNullOrEmpty(A) AndAlso String.Equals(A, B, StringComparison.OrdinalIgnoreCase)
        End Function

        Private Function GetInstalledMap() As Dictionary(Of String, PCL.PluginSummary)
            Dim Map As New Dictionary(Of String, PCL.PluginSummary)(StringComparer.OrdinalIgnoreCase)
            Dim SelfId = GetSelfId()
            Try
                For Each One In Owner.Client.ListInstalled()
                    If One IsNot Nothing AndAlso Not String.IsNullOrEmpty(One.Id) AndAlso Not IsSameId(One.Id, SelfId) Then
                        Map(One.Id) = One
                    End If
                Next
            Catch
            End Try
            Return Map
        End Function

        Private Function GetMarketEntries(St As MarketState) As List(Of MarketPluginEntry)
            Dim Result As New List(Of MarketPluginEntry)()
            If St Is Nothing OrElse St.Index Is Nothing OrElse St.Index.Plugins Is Nothing Then Return Result
            Dim SelfId = GetSelfId()
            For Each Entry In St.Index.Plugins
                If Entry IsNot Nothing AndAlso Entry.Latest IsNot Nothing AndAlso Not IsSameId(Entry.Id, SelfId) Then
                    Result.Add(Entry)
                End If
            Next
            Return Result
        End Function

        Private Function CreateCallbacks() As MarketCardCallbacks
            Return New MarketCardCallbacks With {
                .OnOpenDetail = Sub(Id As String)
                                    Dim Changing = Not String.Equals(_detailId, Id, StringComparison.OrdinalIgnoreCase)
                                    _detailId = Id
                                    RenderAll()
                                    MarketUiKit.ScrollParentToTop(Me)
                                    If Changing Then MarketUiKit.AnimateSlideFadeIn(DetailViewHost, 18, 190)
                                End Sub,
                .OnPrimaryAction = AddressOf HandlePrimaryAction,
                .OnToggleFavorite = Sub(Id As String)
                                        Owner.ToggleFavorite(Id)
                                        RenderAll()
                                    End Sub,
                .OnTagClick = Sub(TagName As String)
                                  Dim LeavingDetail = Not String.IsNullOrEmpty(_detailId)
                                  _tag = If(String.Equals(_tag, TagName, StringComparison.OrdinalIgnoreCase), "", TagName)
                                  _detailId = ""
                                  RenderAll()
                                  If LeavingDetail Then MarketUiKit.AnimateSlideFadeIn(ListViewPanel, -10, 160)
                              End Sub,
                .OnToggleEnable = Sub(State As MarketPluginCardState)
                                      If State.Installed IsNot Nothing Then
                                          BeginToggle(State.Entry, State.Installed, Not State.Installed.Enabled)
                                      End If
                                  End Sub,
                .OnRollback = Sub(State As MarketPluginCardState)
                                  BeginRollback(State.Entry, State.Installed)
                              End Sub,
                .OnUninstall = Sub(State As MarketPluginCardState)
                                   BeginUninstall(State.Entry, State.Installed)
                               End Sub,
                .OnOpenHomepage = Sub(Url As String)
                                      Try
                                          Owner.Host.OpenUrl(Url)
                                      Catch
                                      End Try
                                  End Sub
            }
        End Function

        Private Sub HandlePrimaryAction(State As MarketPluginCardState)
            If State Is Nothing OrElse Not State.PrimaryEnabled Then Return
            Select Case State.PrimaryKind
                Case MarketPrimaryAction.Install
                    BeginInstall(State.Entry, State.Entry.Latest, False)
                Case MarketPrimaryAction.Update
                    BeginInstall(State.Entry, State.Entry.Latest, True, State.Installed)
                Case MarketPrimaryAction.Enable
                    BeginToggle(State.Entry, State.Installed, True)
                Case MarketPrimaryAction.Disable
                    BeginToggle(State.Entry, State.Installed, False)
            End Select
        End Sub

        ' ==================== 横幅区（待重启 / 自更新 / 批量更新 / 通知） ====================

        Private Sub RenderBanners()
            BannersPanel.Children.Clear()
            SelfBar = Nothing
            If Not _alive Then Return

            Dim St = Owner.GetState()
            Dim Entries = GetMarketEntries(St)
            Dim Map = GetInstalledMap()
            Dim Counts = MarketViewModel.ComputeCounts(Entries, Map, Owner)
            Dim SelfId = GetSelfId()
            Dim Upd = Owner.SelfUpdate

            ' 1. 待重启生效横幅
            If Owner.NeedRestart Then
                Dim Card As New MyCard With {.Margin = New Thickness(0, 0, 0, 10)}
                Dim GridRow As New Grid With {.Margin = New Thickness(16, 12, 16, 12)}
                GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
                Card.Children.Add(GridRow)

                Dim Left As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
                Left.Children.Add(MarketUiKit.MakeText("更改已就绪，重启后生效", 13.5, "ColorBrush4", FontWeights.SemiBold))
                Dim SubText = MarketUiKit.MakeText("排队中的更新或回滚将在关闭并重新启动 PCL Harness 后完成替换。", 11.5, "ColorBrushGray2")
                SubText.Margin = New Thickness(0, 3, 12, 0)
                Left.Children.Add(SubText)
                GridRow.Children.Add(Left)

                Dim RestartBtn = MarketUiKit.MakeActionButton("立即重启", True, False, 84)
                AddHandler RestartBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        ConfirmRestart()
                    End Sub
                Grid.SetColumn(RestartBtn, 1)
                GridRow.Children.Add(RestartBtn)
                BannersPanel.Children.Add(Card)
            End If

            ' 2. 市场自更新横幅
            If Upd IsNot Nothing Then
                Dim Installing = Owner.IsInstalling(SelfId)
                Dim Card As New MyCard With {.Margin = New Thickness(0, 0, 0, 10)}
                Dim GridRow As New Grid With {.Margin = New Thickness(16, 12, 16, 12)}
                GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
                Card.Children.Add(GridRow)

                Dim Left As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
                Left.Children.Add(MarketUiKit.MakeText("插件市场 v" & Upd.Version & " 可用", 13.5, "ColorBrush1", FontWeights.SemiBold))
                Dim Desc = If(Not String.IsNullOrWhiteSpace(Upd.Notes), Upd.Notes, "新版本已发布，更新会下载并校验 SHA-256，完成后提示重启。")
                Dim DescText = MarketUiKit.MakeText(Desc, 11.5, "ColorBrushGray2")
                DescText.Margin = New Thickness(0, 3, 12, 0)
                Left.Children.Add(DescText)

                If Installing Then
                    SelfBar = New ProgressBar With {
                        .Height = 6,
                        .Minimum = 0,
                        .Maximum = 100,
                        .Value = Math.Round(Owner.SelfProgress * 100),
                        .Margin = New Thickness(0, 8, 12, 0)
                    }
                    SelfBar.SetResourceReference(ProgressBar.ForegroundProperty, "ColorBrush1")
                    SelfBar.SetResourceReference(ProgressBar.BackgroundProperty, "ColorBrush7")
                    Left.Children.Add(SelfBar)
                End If
                GridRow.Children.Add(Left)

                Dim UpdateBtn = MarketUiKit.MakeActionButton(If(Installing, "更新中…", "更新市场"), True, False, 84)
                UpdateBtn.IsEnabled = Not Installing AndAlso Not BusyIds.Contains(SelfId)
                AddHandler UpdateBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        BusyIds.Add(SelfId)
                        RenderBanners()
                        Owner.UpdateSelfAsync(
                            Sub(Ok As Boolean, Message As String)
                                BusyIds.Remove(SelfId)
                                RenderAll()
                            End Sub)
                    End Sub
                Grid.SetColumn(UpdateBtn, 1)
                GridRow.Children.Add(UpdateBtn)
                BannersPanel.Children.Add(Card)
            End If

            ' 3. 批量可更新横幅
            If Counts.Updatable > 0 AndAlso Not String.Equals(_tab, "updatable", StringComparison.OrdinalIgnoreCase) Then
                Dim UpdatableEntries = Entries.Where(Function(E)
                                                         Dim Inst As PCL.PluginSummary = Nothing
                                                         Return Map.TryGetValue(E.Id, Inst) AndAlso MarketText.CompareVersion(Inst.Version, E.Latest.Version) < 0
                                                     End Function).ToList()
                Dim Names = String.Join("、", UpdatableEntries.Select(Function(E) E.DisplayName).ToArray())

                Dim Card As New MyCard With {.Margin = New Thickness(0, 0, 0, 10)}
                Dim GridRow As New Grid With {.Margin = New Thickness(16, 11, 16, 11)}
                GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
                Card.Children.Add(GridRow)

                Dim Left As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
                Left.Children.Add(MarketUiKit.MakeText("有 " & UpdatableEntries.Count.ToString() & " 个已安装插件可更新", 13, "ColorBrush1", FontWeights.SemiBold))
                Dim SubText = MarketUiKit.MakeText(Names, 11.5, "ColorBrushGray2")
                SubText.Margin = New Thickness(0, 2, 12, 0)
                Left.Children.Add(SubText)
                GridRow.Children.Add(Left)

                Dim Right As New StackPanel With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Center}
                Dim ViewBtn = MarketUiKit.MakeActionButton("查看", False, False, 58)
                AddHandler ViewBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        _tab = "updatable"
                        RenderAll()
                    End Sub
                Right.Children.Add(ViewBtn)

                Dim AllBtn = MarketUiKit.MakeActionButton("全部更新", True, False, 82)
                AllBtn.Margin = New Thickness(8, 0, 0, 0)
                AddHandler AllBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        BeginUpdateAll(UpdatableEntries, Map)
                    End Sub
                Right.Children.Add(AllBtn)
                Grid.SetColumn(Right, 1)
                GridRow.Children.Add(Right)
                BannersPanel.Children.Add(Card)
            End If

            ' 4. 错误与警告通知
            If Not String.IsNullOrEmpty(St.ErrorText) Then
                AddNotice(St.ErrorText, True)
            End If
            If St.Warnings IsNot Nothing AndAlso St.Warnings.Count > 0 Then
                AddNotice(String.Join(vbCrLf, St.Warnings.Take(3).ToArray()), False)
            End If
            If St.Index Is Nothing AndAlso Not St.Loading AndAlso String.IsNullOrEmpty(St.ErrorText) Then
                AddNotice("还没有索引内容。点右上角「↻」从网络读取；也可以在插件设置里更换索引地址。", False)
            End If
        End Sub

        Private Sub AddNotice(Text As String, IsError As Boolean)
            Dim Box As New Border With {
                .CornerRadius = New CornerRadius(6),
                .Padding = New Thickness(12, 9, 12, 9),
                .Margin = New Thickness(0, 0, 0, 10)
            }
            If IsError Then
                Box.SetResourceReference(Border.BackgroundProperty, "ColorBrushRedBack")
            Else
                Box.SetResourceReference(Border.BackgroundProperty, "ColorBrush7")
            End If
            Box.Child = MarketUiKit.MakeText(Text, 11.5, If(IsError, "ColorBrushRedLight", "ColorBrushGray2"))
            BannersPanel.Children.Add(Box)
        End Sub

        ' ==================== 控制卡（标签 / 筛选 / 状态） ====================

        Private Sub RenderControlBar()
            Dim St = Owner.GetState()
            Dim Entries = GetMarketEntries(St)
            Dim Map = GetInstalledMap()
            Dim Counts = MarketViewModel.ComputeCounts(Entries, Map, Owner)

            TabsPanel.Children.Clear()
            TabsPanel.Children.Add(MakeTab("发现", Counts.Discover, "discover"))
            TabsPanel.Children.Add(MakeTab("可更新", Counts.Updatable, "updatable"))
            TabsPanel.Children.Add(MakeTab("已安装", Counts.Installed, "installed"))
            TabsPanel.Children.Add(MakeTab("收藏", Counts.Favorites, "favorites"))

            TagsPanel.Children.Clear()
            TagsPanel.Children.Add(MarketUiKit.MakeTagChip("全部", String.IsNullOrEmpty(_tag),
                Sub()
                    _tag = ""
                    RenderControlBar()
                    RenderListCards()
                End Sub))
            Dim QuickTags = MarketViewModel.CollectQuickTags(Entries, 5)
            For Each TagName In QuickTags
                Dim TargetTag = TagName
                Dim Active = String.Equals(_tag, TargetTag, StringComparison.OrdinalIgnoreCase)
                TagsPanel.Children.Add(MarketUiKit.MakeTagChip("#" & TargetTag, Active,
                    Sub()
                        _tag = If(Active, "", TargetTag)
                        RenderControlBar()
                        RenderListCards()
                    End Sub))
            Next
            If Not String.IsNullOrEmpty(_tag) AndAlso
               Not QuickTags.Any(Function(T) String.Equals(T, _tag, StringComparison.OrdinalIgnoreCase)) Then
                Dim ActiveTag = _tag
                TagsPanel.Children.Add(MarketUiKit.MakeTagChip("#" & ActiveTag, True,
                    Sub()
                        _tag = ""
                        RenderControlBar()
                        RenderListCards()
                    End Sub))
            End If

            Dim Parts As New List(Of String)()
            If St.Loading Then Parts.Add("刷新中…")
            Parts.Add(Counts.Discover.ToString() & " 个插件")
            If Counts.Installed > 0 Then
                Parts.Add("已装 " & Counts.Installed.ToString() & "（启用 " & Counts.Enabled.ToString() & "）")
            End If
            If St.FetchedAt <> DateTime.MinValue Then Parts.Add("更新于 " & St.FetchedAt.ToLocalTime().ToString("MM-dd HH:mm"))
            If Not String.IsNullOrEmpty(St.SourceUrl) Then Parts.Add(MarketClient.HostOf(St.SourceUrl))
            If St.FromCache Then Parts.Add("缓存")
            StatusText.Text = String.Join(Space, Parts.ToArray())

            RefreshButton.IsEnabled = Not St.Loading
            ToolTipService.SetToolTip(RefreshButton, If(St.Loading, "正在刷新索引…", "刷新索引"))
        End Sub

        Private Function MakeTab(Text As String, Count As Integer, Key As String) As MyButton
            Dim Value As New MyButton With {
                .Text = Text & " " & Count.ToString(),
                .Height = 30,
                .MinWidth = 0,
                .Padding = New Thickness(14, 0, 14, 0),
                .Margin = New Thickness(0, 0, 6, 0)
            }
            If String.Equals(_tab, Key, StringComparison.OrdinalIgnoreCase) Then
                Value.ColorType = MyButton.ColorState.Highlight
            End If
            AddHandler Value.Click,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    _tab = Key
                    RenderAll()
                End Sub
            Return Value
        End Function

        ' ==================== 列表渲染（1/2 列自适应） ====================

        Private Sub RenderListCards()
            If Not _alive OrElse CardsHost Is Nothing Then Return
            ProgressBars.Clear()
            ProgressLabels.Clear()

            Dim St = Owner.GetState()
            Dim Entries = GetMarketEntries(St)
            Dim Map = GetInstalledMap()
            Dim Shown = MarketViewModel.FilterAndSort(Entries, Map, Owner, _tab, _tag, _keyword, _sort)

            If Shown.Count = 0 Then
                CardsHost.Content = BuildEmptyCard(St)
                Return
            End If

            Dim Callbacks = CreateCallbacks()
            If _isGrid Then
                Dim GridPanel As New Grid()
                GridPanel.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                GridPanel.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(12)})
                GridPanel.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})

                Dim RowCount = CInt(Math.Ceiling(Shown.Count / 2.0))
                For R = 0 To RowCount - 1
                    GridPanel.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
                    If R < RowCount - 1 Then
                        GridPanel.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(12)})
                    End If
                Next

                For I = 0 To Shown.Count - 1
                    Dim State = MarketViewModel.BuildCardState(Shown(I), Map, Owner, BusyIds)
                    Dim CardEl = MarketCardView.Build(State, True, Callbacks, ProgressBars, ProgressLabels)
                    Grid.SetRow(CardEl, (I \ 2) * 2)
                    Grid.SetColumn(CardEl, If(I Mod 2 = 0, 0, 2))
                    GridPanel.Children.Add(CardEl)
                Next
                CardsHost.Content = GridPanel
            Else
                Dim Stack As New StackPanel()
                For Each Entry In Shown
                    Dim State = MarketViewModel.BuildCardState(Entry, Map, Owner, BusyIds)
                    Stack.Children.Add(MarketCardView.Build(State, False, Callbacks, ProgressBars, ProgressLabels))
                Next
                CardsHost.Content = Stack
            End If
        End Sub

        Private Function BuildEmptyCard(St As MarketState) As MyCard
            Dim Card As New MyCard With {.Margin = New Thickness(0)}
            Dim Panel As New StackPanel With {.Margin = New Thickness(20, 28, 20, 28), .HorizontalAlignment = HorizontalAlignment.Center}
            Card.Children.Add(Panel)

            Dim TitleText As String
            Dim HintText As String
            Dim ShowReset = False

            If St.Loading AndAlso St.Index Is Nothing Then
                TitleText = "正在读取索引…"
                HintText = "请稍候。"
            ElseIf St.Index Is Nothing Then
                TitleText = "索引还没有加载"
                HintText = "点击右上角「↻」从网络获取最新索引。"
            ElseIf Not String.IsNullOrEmpty(_keyword) OrElse Not String.IsNullOrEmpty(_tag) Then
                TitleText = "没有匹配的插件"
                HintText = "尝试切换分类、清空标签筛选或换个关键词。"
                ShowReset = True
            ElseIf _tab = "favorites" Then
                TitleText = "还没有收藏的插件"
                HintText = "点击卡片右下角的「☆」即可把常用插件收藏到这里。"
            ElseIf _tab = "installed" Then
                TitleText = "尚未安装市场中的插件"
                HintText = "在「发现」页选择插件并点击「安装」开始使用。"
            ElseIf _tab = "updatable" Then
                TitleText = "所有插件都是最新版本"
                HintText = "有新版本发布时，这里会自动提示。"
            Else
                TitleText = "索引里还没有插件"
                HintText = "稍后刷新试试。"
            End If

            Dim Title = MarketUiKit.MakeText(TitleText, 14, "ColorBrush1", FontWeights.SemiBold, False)
            Title.HorizontalAlignment = HorizontalAlignment.Center
            Panel.Children.Add(Title)

            Dim Hint = MarketUiKit.MakeText(HintText, 12, "ColorBrushGray2")
            Hint.HorizontalAlignment = HorizontalAlignment.Center
            Hint.TextAlignment = TextAlignment.Center
            Hint.Margin = New Thickness(0, 6, 0, 0)
            Panel.Children.Add(Hint)

            If ShowReset Then
                Dim ResetBtn = MarketUiKit.MakeActionButton("重置筛选", False, False, 88)
                ResetBtn.Margin = New Thickness(0, 12, 0, 0)
                ResetBtn.HorizontalAlignment = HorizontalAlignment.Center
                AddHandler ResetBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        _tab = "discover"
                        _tag = ""
                        _keyword = ""
                        SearchBox.Text = ""
                        RenderAll()
                    End Sub
                Panel.Children.Add(ResetBtn)
            End If
            Return Card
        End Function

        ' ==================== 独立详情渲染 ====================

        Private Sub RenderDetail()
            Dim St = Owner.GetState()
            Dim Entries = GetMarketEntries(St)
            Dim Entry = Entries.FirstOrDefault(Function(E) String.Equals(E.Id, _detailId, StringComparison.OrdinalIgnoreCase))
            If Entry Is Nothing Then
                _detailId = ""
                RenderAll()
                Return
            End If
            Dim Map = GetInstalledMap()
            Dim State = MarketViewModel.BuildCardState(Entry, Map, Owner, BusyIds)
            DetailViewHost.Content = MarketDetailView.Build(
                State,
                _isCompactDetail,
                CreateCallbacks(),
                Sub()
                    _detailId = ""
                    RenderAll()
                    MarketUiKit.AnimateSlideFadeIn(ListViewPanel, -10, 160)
                End Sub,
                AddressOf CopySha256,
                ProgressBars,
                ProgressLabels)
        End Sub

        Private Sub CopySha256(Hash As String)
            Try
                Clipboard.SetText(Hash)
                Owner.Host.Hint("已复制完整 SHA-256。", PCL.HintType.Green)
            Catch ex As Exception
                Owner.Host.Hint("复制失败：" & ex.Message, PCL.HintType.Red)
            End Try
        End Sub

        ' ==================== 业务操作确认 ====================

        Private Sub ConfirmRestart()
            Try
                Dim Answer = Owner.Host.Ask("立即重启 PCL Harness？未保存的操作会丢失。", "重启启动器", "立即重启", "稍后")
                If String.Equals(Answer, "立即重启", StringComparison.Ordinal) Then
                    PCL.ModBase.RestartLauncher()
                End If
            Catch ex As Exception
                Owner.Host.Hint("无法重启启动器：" & ex.Message, PCL.HintType.Red)
            End Try
        End Sub

        Private Sub BeginUpdateAll(Updatables As List(Of MarketPluginEntry), Map As Dictionary(Of String, PCL.PluginSummary))
            Dim Eligible = Updatables.Where(Function(E)
                                                Dim S = MarketViewModel.BuildCardState(E, Map, Owner, BusyIds)
                                                Return S.Installable
                                            End Function).ToList()
            If Eligible.Count = 0 Then
                Owner.Host.Hint("没有兼容当前启动器且可更新的插件。", PCL.HintType.Red)
                Return
            End If
            Dim Names = String.Join("、", Eligible.Select(Function(E) E.DisplayName & " v" & E.Latest.Version).ToArray())
            Dim Prompt = "批量更新以下 " & Eligible.Count.ToString() & " 个插件？" & vbCrLf & vbCrLf &
                         Names & vbCrLf & vbCrLf &
                         "插件目录会被替换，data 目录和设置保留。若旧版本正在运行，完成后需重启启动器生效。"
            If Owner.Host.Ask(Prompt, "全部更新", "继续", "取消") <> "继续" Then Return

            RunUpdateQueue(Eligible, 0)
        End Sub

        Private Sub RunUpdateQueue(Queue As List(Of MarketPluginEntry), Index As Integer)
            If Index >= Queue.Count Then
                RenderAll()
                Return
            End If
            Dim Entry = Queue(Index)
            BusyIds.Add(Entry.Id)
            RenderAll()
            Owner.InstallAsync(Entry, Entry.Latest,
                Sub(Ok As Boolean, Message As String)
                    BusyIds.Remove(Entry.Id)
                    RunUpdateQueue(Queue, Index + 1)
                End Sub)
        End Sub

        Private Sub BeginInstall(Entry As MarketPluginEntry, Release As MarketRelease, IsUpdate As Boolean, Optional Inst As PCL.PluginSummary = Nothing)
            Dim Prompt As String
            If IsUpdate Then
                Prompt = "把「" & Entry.DisplayName & "」更新到 v" & Release.Version & "？" & vbCrLf & vbCrLf &
                         "插件目录会被替换，data 目录和设置保留。若旧版本正在运行，新版本通常要重启启动器后才生效。"
            Else
                Prompt = "从索引安装「" & Entry.DisplayName & "」v" & Release.Version & "？" & vbCrLf & vbCrLf &
                         "下载后会校验 SHA-256；安装完成后插件默认不启用。"
            End If
            Dim Title = If(IsUpdate, "更新插件", "安装插件")
            If Owner.Host.Ask(Prompt, Title, "继续", "取消") <> "继续" Then Return

            BusyIds.Add(Entry.Id)
            Owner.InstallAsync(Entry, Release,
                Sub(Ok As Boolean, Message As String)
                    BusyIds.Remove(Entry.Id)
                    RenderAll()
                End Sub)
            RenderAll()
        End Sub

        Private Sub BeginRollback(Entry As MarketPluginEntry, Inst As PCL.PluginSummary)
            If Inst Is Nothing Then Return
            Dim Prompt = "回滚「" & Entry.DisplayName & "」到上一版本？" & vbCrLf & vbCrLf &
                         "启动器会换回最近一份备份；如果插件正在运行，会先排队，重启启动器后生效。"
            If Owner.Host.Ask(Prompt, "回滚插件", "回滚", "取消") <> "回滚" Then Return

            BusyIds.Add(Entry.Id)
            RenderAll()
            Owner.RollbackAsync(Entry.Id, Entry.DisplayName,
                Sub(Ok As Boolean, Message As String)
                    BusyIds.Remove(Entry.Id)
                    RenderAll()
                End Sub)
        End Sub

        Private Sub BeginUninstall(Entry As MarketPluginEntry, Inst As PCL.PluginSummary)
            If Inst IsNot Nothing AndAlso Inst.Loaded Then
                Owner.Host.Message("卸载插件",
                    "「" & Entry.DisplayName & "」正在运行，插件文件被启动器占用，现在无法删除。" & vbCrLf & vbCrLf &
                    "请先在「插件」页禁用它，关闭并重新启动启动器，再回到这里卸载。")
                Return
            End If

            Dim Prompt = "卸载「" & Entry.DisplayName & "」v" & Inst.Version & "？" & vbCrLf & vbCrLf &
                         "插件目录会被移到系统回收站（旧版启动器为 Plugins\.trash），data 目录与设置保留。"
            If Owner.Host.Ask(Prompt, "卸载插件", "卸载", "取消") <> "卸载" Then Return

            BusyIds.Add(Entry.Id)
            RenderAll()
            Owner.UninstallAsync(Entry.Id, Entry.DisplayName,
                Sub(Ok As Boolean, Message As String)
                    BusyIds.Remove(Entry.Id)
                    RenderAll()
                End Sub)
        End Sub

        Private Sub BeginToggle(Entry As MarketPluginEntry, Inst As PCL.PluginSummary, Enable As Boolean)
            If Enable Then
                Dim Prompt = "启用「" & Entry.DisplayName & "」会立即加载并运行它的代码。" & vbCrLf & vbCrLf &
                             "只启用你信任来源的插件。"
                If Owner.Host.Ask(Prompt, "启用插件", "启用", "取消") <> "启用" Then Return
            End If

            BusyIds.Add(Entry.Id)
            RenderAll()
            Owner.SetEnabledAsync(Entry.Id, Entry.DisplayName, Enable,
                Sub(Ok As Boolean, Message As String)
                    BusyIds.Remove(Entry.Id)
                    RenderAll()
                End Sub)
        End Sub

    End Class

End Namespace
