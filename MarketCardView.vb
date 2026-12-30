Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Input
Imports System.Windows.Media
Imports PCL

Namespace PCLHarness.Market

    ''' <summary>卡片与详情页共用的操作回调集合。</summary>
    Friend Class MarketCardCallbacks
        Public Property OnOpenDetail As Action(Of String)
        Public Property OnPrimaryAction As Action(Of MarketPluginCardState)
        Public Property OnToggleFavorite As Action(Of String)
        Public Property OnTagClick As Action(Of String)
        Public Property OnToggleEnable As Action(Of MarketPluginCardState)
        Public Property OnRollback As Action(Of MarketPluginCardState)
        Public Property OnUninstall As Action(Of MarketPluginCardState)
        Public Property OnOpenHomepage As Action(Of String)
    End Class

    ''' <summary>插件市场列表卡片视图：支持双列网格与单列紧凑两种形态。</summary>
    Friend Module MarketCardView

        Private _overflowMenuOpen As Boolean
        Private _overflowClosedAtUtc As DateTime = DateTime.MinValue
        Private _pressedCardId As String = ""

        Friend Function Build(State As MarketPluginCardState,
                              IsGrid As Boolean,
                              Callbacks As MarketCardCallbacks,
                              ProgressBars As Dictionary(Of String, ProgressBar),
                              ProgressLabels As Dictionary(Of String, TextBlock)) As FrameworkElement
            If IsGrid Then
                Return BuildGridCard(State, Callbacks, ProgressBars, ProgressLabels)
            End If
            Return BuildRowCard(State, Callbacks, ProgressBars, ProgressLabels)
        End Function

        Private Function CreateCardShell(State As MarketPluginCardState,
                                         Callbacks As MarketCardCallbacks,
                                         IsGrid As Boolean) As MyCard
            Dim Card As New MyCard With {
                .Margin = If(IsGrid, New Thickness(0), New Thickness(0, 0, 0, 10)),
                .VerticalAlignment = If(IsGrid, VerticalAlignment.Stretch, VerticalAlignment.Top),
                .Cursor = Cursors.Hand
            }
            If Not State.Compatible Then Card.Opacity = 0.85

            AddHandler Card.PreviewMouseLeftButtonDown,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    If _overflowMenuOpen OrElse
                       (DateTime.UtcNow - _overflowClosedAtUtc).TotalMilliseconds < 250 OrElse
                       MarketUiKit.IsClickInsideInteractiveChild(E.OriginalSource, Card) Then
                        _pressedCardId = ""
                        Return
                    End If
                    _pressedCardId = State.Entry.Id
                End Sub
            AddHandler Card.MouseLeave,
                Sub(Sender As Object, E As MouseEventArgs)
                    If String.Equals(_pressedCardId, State.Entry.Id, StringComparison.OrdinalIgnoreCase) Then
                        _pressedCardId = ""
                    End If
                End Sub
            AddHandler Card.MouseLeftButtonUp,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    Dim Matched = String.Equals(_pressedCardId, State.Entry.Id, StringComparison.OrdinalIgnoreCase)
                    _pressedCardId = ""
                    If Not Matched OrElse
                       _overflowMenuOpen OrElse
                       (DateTime.UtcNow - _overflowClosedAtUtc).TotalMilliseconds < 250 Then
                        Return
                    End If
                    If Callbacks Is Nothing OrElse Callbacks.OnOpenDetail Is Nothing Then Return
                    If MarketUiKit.IsClickInsideInteractiveChild(E.OriginalSource, Card) Then Return
                    Callbacks.OnOpenDetail.Invoke(State.Entry.Id)
                End Sub
            Return Card
        End Function

        Private Function BuildGridCard(State As MarketPluginCardState,
                                       Callbacks As MarketCardCallbacks,
                                       ProgressBars As Dictionary(Of String, ProgressBar),
                                       ProgressLabels As Dictionary(Of String, TextBlock)) As FrameworkElement
            Dim Entry = State.Entry
            Dim Card = CreateCardShell(State, Callbacks, True)

            Dim Layout As New Grid With {.Margin = New Thickness(16, 14, 16, 12)}
            Layout.RowDefinitions.Add(New RowDefinition With {.Height = New GridLength(1, GridUnitType.Star)})
            Layout.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
            Card.Children.Add(Layout)

            ' ---------- 上部主体 ----------
            Dim TopPanel As New StackPanel()
            Grid.SetRow(TopPanel, 0)
            Layout.Children.Add(TopPanel)

            Dim HeaderGrid As New Grid()
            HeaderGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            HeaderGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})

            Dim IconBadge = MarketUiKit.MakeIconBadge(Entry, 52, 28)
            IconBadge.Margin = New Thickness(0, 0, 12, 0)
            Grid.SetColumn(IconBadge, 0)
            HeaderGrid.Children.Add(IconBadge)

            Dim HeadText As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
            Grid.SetColumn(HeadText, 1)
            HeaderGrid.Children.Add(HeadText)

            HeadText.Children.Add(BuildTitleRow(State, True))

            Dim MetaText = BuildMetaLine(State, True)
            If MetaText IsNot Nothing Then
                MetaText.Margin = New Thickness(0, 4, 0, 0)
                HeadText.Children.Add(MetaText)
            End If
            TopPanel.Children.Add(HeaderGrid)

            Dim Summary = If(Not String.IsNullOrEmpty(Entry.Summary), Entry.Summary, Entry.Description)
            If Not String.IsNullOrEmpty(Summary) Then
                Dim SummaryText = MarketUiKit.MakeText(Summary, 12, "ColorBrushGray2")
                SummaryText.Margin = New Thickness(0, 10, 0, 0)
                SummaryText.MaxHeight = 38
                SummaryText.LineHeight = 19
                SummaryText.TextTrimming = TextTrimming.CharacterEllipsis
                TopPanel.Children.Add(SummaryText)
            End If

            Dim CompatNotice = BuildCompatNotice(State)
            If CompatNotice IsNot Nothing Then
                CompatNotice.Margin = New Thickness(0, 6, 0, 0)
                TopPanel.Children.Add(CompatNotice)
            End If

            If State.IsInstalling Then
                TopPanel.Children.Add(BuildProgressRow(State, ProgressBars, ProgressLabels, 8))
            End If

            ' ---------- 底部分隔线 + 标签与操作栏 ----------
            Dim FooterWrap As New StackPanel With {.Margin = New Thickness(0, 12, 0, 0)}
            Grid.SetRow(FooterWrap, 1)
            Layout.Children.Add(FooterWrap)

            Dim Divider As New Border With {
                .Height = 1,
                .Margin = New Thickness(0, 0, 0, 10),
                .Opacity = 0.65
            }
            Divider.SetResourceReference(Border.BackgroundProperty, "ColorBrush6")
            FooterWrap.Children.Add(Divider)

            Dim FooterGrid As New Grid()
            FooterGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            FooterGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

            Dim TagsWrap As New WrapPanel With {.VerticalAlignment = VerticalAlignment.Center}
            For Each TagName In GetDisplayTags(State, 2)
                Dim TargetTag = TagName
                TagsWrap.Children.Add(MarketUiKit.MakeTagChip("#" & TargetTag, False,
                    Sub()
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnTagClick IsNot Nothing Then
                            Callbacks.OnTagClick.Invoke(TargetTag)
                        End If
                    End Sub))
            Next
            Grid.SetColumn(TagsWrap, 0)
            FooterGrid.Children.Add(TagsWrap)

            Dim Actions = BuildActionButtons(State, Callbacks, False)
            Grid.SetColumn(Actions, 1)
            FooterGrid.Children.Add(Actions)

            FooterWrap.Children.Add(FooterGrid)
            Return Card
        End Function

        Private Function BuildRowCard(State As MarketPluginCardState,
                                      Callbacks As MarketCardCallbacks,
                                      ProgressBars As Dictionary(Of String, ProgressBar),
                                      ProgressLabels As Dictionary(Of String, TextBlock)) As FrameworkElement
            Dim Entry = State.Entry
            Dim Card = CreateCardShell(State, Callbacks, False)

            Dim Layout As New Grid With {.Margin = New Thickness(16, 14, 16, 14)}
            Layout.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Layout.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Layout.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Card.Children.Add(Layout)

            Dim IconBadge = MarketUiKit.MakeIconBadge(Entry, 52, 28)
            IconBadge.Margin = New Thickness(0, 2, 14, 0)
            Grid.SetColumn(IconBadge, 0)
            Layout.Children.Add(IconBadge)

            Dim Middle As New StackPanel With {.Margin = New Thickness(0, 0, 14, 0), .VerticalAlignment = VerticalAlignment.Center}
            Grid.SetColumn(Middle, 1)
            Layout.Children.Add(Middle)

            Middle.Children.Add(BuildTitleRow(State, False))

            Dim Summary = If(Not String.IsNullOrEmpty(Entry.Summary), Entry.Summary, Entry.Description)
            If Not String.IsNullOrEmpty(Summary) Then
                Dim SummaryText = MarketUiKit.MakeText(Summary, 12, "ColorBrushGray2")
                SummaryText.Margin = New Thickness(0, 4, 0, 0)
                SummaryText.LineHeight = 18
                Middle.Children.Add(SummaryText)
            End If

            Dim MetaText = BuildMetaLine(State, False)
            If MetaText IsNot Nothing Then
                MetaText.Margin = New Thickness(0, 4, 0, 0)
                Middle.Children.Add(MetaText)
            End If

            Dim DisplayTags = GetDisplayTags(State, 3)
            If DisplayTags.Count > 0 Then
                Dim TagsWrap As New WrapPanel With {.Margin = New Thickness(0, 6, 0, 0)}
                For Each TagName In DisplayTags
                    Dim TargetTag = TagName
                    TagsWrap.Children.Add(MarketUiKit.MakeTagChip("#" & TargetTag, False,
                        Sub()
                            If Callbacks IsNot Nothing AndAlso Callbacks.OnTagClick IsNot Nothing Then
                                Callbacks.OnTagClick.Invoke(TargetTag)
                            End If
                        End Sub))
                Next
                Middle.Children.Add(TagsWrap)
            End If

            Dim CompatNotice = BuildCompatNotice(State)
            If CompatNotice IsNot Nothing Then
                CompatNotice.Margin = New Thickness(0, 5, 0, 0)
                Middle.Children.Add(CompatNotice)
            End If

            If State.IsInstalling Then
                Middle.Children.Add(BuildProgressRow(State, ProgressBars, ProgressLabels, 8))
            End If

            Dim Actions = BuildActionButtons(State, Callbacks, True)
            Actions.VerticalAlignment = VerticalAlignment.Center
            Grid.SetColumn(Actions, 2)
            Layout.Children.Add(Actions)

            Return Card
        End Function

        Private Function BuildTitleRow(State As MarketPluginCardState, Compact As Boolean) As WrapPanel
            Dim Entry = State.Entry
            Dim Row As New WrapPanel With {.VerticalAlignment = VerticalAlignment.Center}

            Dim NameText = MarketUiKit.MakeText(Entry.DisplayName, 14.5, "ColorBrush1", FontWeights.SemiBold, False)
            NameText.Margin = New Thickness(0, 0, 6, 0)
            NameText.VerticalAlignment = VerticalAlignment.Center
            Row.Children.Add(NameText)

            Dim VersionText = MarketUiKit.MakeText("v" & Entry.Latest.Version, 11.5, "ColorBrushGray2", Nothing, False)
            VersionText.Margin = New Thickness(0, 1, 6, 0)
            VersionText.VerticalAlignment = VerticalAlignment.Center
            Row.Children.Add(VersionText)

            If Not Compact AndAlso State.Installed IsNot Nothing Then
                Dim LocalText = MarketUiKit.MakeText("（已装 v" & State.Installed.Version & "）", 11, "ColorBrushGray3", Nothing, False)
                LocalText.Margin = New Thickness(0, 1, 6, 0)
                LocalText.VerticalAlignment = VerticalAlignment.Center
                Row.Children.Add(LocalText)
            End If

            If State.IsOfficial Then
                Row.Children.Add(MarketUiKit.MakePill("官方", "primary"))
            ElseIf Entry.Featured Then
                Row.Children.Add(MarketUiKit.MakePill("推荐", "primary"))
            End If

            If Not State.Compatible Then
                Row.Children.Add(MarketUiKit.MakePill("不兼容", "error"))
            ElseIf State.HasUpdate Then
                Row.Children.Add(MarketUiKit.MakePill("可更新", "warning"))
            ElseIf State.Installed IsNot Nothing Then
                Row.Children.Add(MarketUiKit.MakePill(If(State.Installed.Enabled, "已启用", "已禁用"),
                                                      If(State.Installed.Enabled, "success", "neutral")))
            End If

            Return Row
        End Function

        Private Function BuildMetaLine(State As MarketPluginCardState, Compact As Boolean) As TextBlock
            Dim Entry = State.Entry
            Dim Latest = Entry.Latest
            Dim Parts As New List(Of String)()
            If Not String.IsNullOrEmpty(Entry.Author) Then
                Parts.Add(If(Compact, Entry.Author, "作者 " & Entry.Author))
            End If
            If Latest.Size > 0 Then Parts.Add(MarketText.FormatSize(Latest.Size))
            If Entry.HasDownloads Then
                Parts.Add("下载 " & Entry.Downloads.Value.ToString("N0", CultureInfo.InvariantCulture))
            End If
            If State.LauncherRange <> "" Then
                Parts.Add(If(Compact, "适配 " & State.LauncherRange, "适配 " & State.LauncherRange))
            ElseIf Not State.ApiCompatible Then
                Parts.Add("需要 API v" & Latest.MinApiVersion.ToString())
            End If
            If Parts.Count = 0 Then Return Nothing
            Dim Meta = MarketUiKit.MakeText(String.Join(" · ", Parts.ToArray()), 11, "ColorBrushGray2")
            If Compact Then
                Meta.TextWrapping = TextWrapping.NoWrap
                Meta.TextTrimming = TextTrimming.CharacterEllipsis
            End If
            Return Meta
        End Function

        Private Function BuildCompatNotice(State As MarketPluginCardState) As TextBlock
            If State.Compatible Then Return Nothing
            Dim Message As String
            If Not State.HostCompatible AndAlso Not State.ApiCompatible Then
                Message = "需要启动器 " & State.LauncherRange & " / API v" & State.Entry.Latest.MinApiVersion.ToString() &
                          "（当前 v" & State.HostVersion & " / v" & State.CurrentApiVersion.ToString() & "）"
            ElseIf Not State.HostCompatible Then
                Message = "当前启动器 v" & State.HostVersion & " 不在适配范围（" & State.LauncherRange & "）"
            Else
                Message = "需要插件 API v" & State.Entry.Latest.MinApiVersion.ToString() &
                          "，当前宿主为 v" & State.CurrentApiVersion.ToString()
            End If
            Return MarketUiKit.MakeText(Message, 11, "ColorBrushRedLight")
        End Function

        Private Function BuildProgressRow(State As MarketPluginCardState,
                                          ProgressBars As Dictionary(Of String, ProgressBar),
                                          ProgressLabels As Dictionary(Of String, TextBlock),
                                          TopMargin As Double) As StackPanel
            Dim Wrap As New StackPanel With {.Margin = New Thickness(0, TopMargin, 0, 0)}
            Dim Pct = CInt(Math.Round(State.InstallProgress * 100))

            Dim Header As New Grid()
            Header.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Header.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Dim Tip = MarketUiKit.MakeText("正在下载并校验 SHA-256…", 11, "ColorBrushGray2", Nothing, False)
            Grid.SetColumn(Tip, 0)
            Header.Children.Add(Tip)
            Dim PctText = MarketUiKit.MakeText(Pct.ToString() & "%", 11, "ColorBrush1", FontWeights.Medium, False)
            Grid.SetColumn(PctText, 1)
            Header.Children.Add(PctText)
            Wrap.Children.Add(Header)

            Dim Bar As New ProgressBar With {
                .Height = 6,
                .Minimum = 0,
                .Maximum = 100,
                .Value = Pct,
                .Margin = New Thickness(0, 4, 0, 0)
            }
            Bar.SetResourceReference(ProgressBar.ForegroundProperty, "ColorBrush1")
            Bar.SetResourceReference(ProgressBar.BackgroundProperty, "ColorBrush7")
            Wrap.Children.Add(Bar)

            If ProgressBars IsNot Nothing Then ProgressBars(State.Entry.Id) = Bar
            If ProgressLabels IsNot Nothing Then ProgressLabels(State.Entry.Id) = PctText
            Return Wrap
        End Function

        Private Function BuildActionButtons(State As MarketPluginCardState,
                                            Callbacks As MarketCardCallbacks,
                                            RowMode As Boolean) As StackPanel
            Dim Entry = State.Entry
            Dim Panel As New StackPanel With {
                .Orientation = Orientation.Horizontal,
                .HorizontalAlignment = HorizontalAlignment.Right,
                .VerticalAlignment = VerticalAlignment.Center
            }

            If Not State.IsSelf Then
                Dim FavBtn = MarketUiKit.MakeFavoriteIconButton(State.IsFavorite, Not State.IsBusy,
                    Sub()
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnToggleFavorite IsNot Nothing Then
                            Callbacks.OnToggleFavorite.Invoke(Entry.Id)
                        End If
                    End Sub)
                FavBtn.Margin = New Thickness(0, 0, 6, 0)
                Panel.Children.Add(FavBtn)
            End If

            If State.PrimaryKind = MarketPrimaryAction.Enable Then
                Panel.Children.Add(MarketUiKit.MakeEnableIconButton("启用插件", State.PrimaryEnabled,
                    Sub()
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnPrimaryAction IsNot Nothing Then
                            Callbacks.OnPrimaryAction.Invoke(State)
                        End If
                    End Sub))
            ElseIf State.PrimaryKind = MarketPrimaryAction.Disable Then
                Panel.Children.Add(MarketUiKit.MakeDisableIconButton("禁用插件", State.PrimaryEnabled,
                    Sub()
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnPrimaryAction IsNot Nothing Then
                            Callbacks.OnPrimaryAction.Invoke(State)
                        End If
                    End Sub))
            Else
                Dim PrimaryBtn = MarketUiKit.MakeActionButton(State.PrimaryText, State.PrimaryHighlight, False, If(RowMode, 76, 68))
                PrimaryBtn.IsEnabled = State.PrimaryEnabled
                If Not String.IsNullOrEmpty(State.PrimaryTooltip) Then
                    ToolTipService.SetToolTip(PrimaryBtn, State.PrimaryTooltip)
                    ToolTipService.SetShowOnDisabled(PrimaryBtn, True)
                End If
                AddHandler PrimaryBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        E.Handled = True
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnPrimaryAction IsNot Nothing Then
                            Callbacks.OnPrimaryAction.Invoke(State)
                        End If
                    End Sub
                Panel.Children.Add(PrimaryBtn)
            End If

            Dim MoreBtn = MarketUiKit.MakeCompactIconButton("⋯", "更多操作")
            MoreBtn.Margin = New Thickness(6, 0, 0, 0)
            MoreBtn.IsEnabled = Not State.IsBusy
            AddHandler MoreBtn.Click,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    E.Handled = True
                    OpenOverflowMenu(MoreBtn, State, Callbacks)
                End Sub
            Panel.Children.Add(MoreBtn)

            Return Panel
        End Function

        Private Function GetDisplayTags(State As MarketPluginCardState, MaxCount As Integer) As List(Of String)
            Dim Result As New List(Of String)()
            If State Is Nothing OrElse State.Entry Is Nothing OrElse State.Entry.Tags Is Nothing Then Return Result
            For Each Raw In State.Entry.Tags
                Dim TagName = If(Raw, "").Trim()
                If TagName.Length = 0 Then Continue For
                If State.IsOfficial AndAlso String.Equals(TagName, "官方", StringComparison.OrdinalIgnoreCase) Then Continue For
                Result.Add(TagName)
                If Result.Count >= MaxCount Then Exit For
            Next
            Return Result
        End Function

        Private Sub OpenOverflowMenu(Anchor As FrameworkElement,
                                     State As MarketPluginCardState,
                                     Callbacks As MarketCardCallbacks)
            Dim Entry = State.Entry
            Dim Inst = State.Installed
            Dim Menu As New ContextMenu()

            Dim DetailItem As New MenuItem With {.Header = "查看详情"}
            AddHandler DetailItem.Click,
                Sub(Sender As Object, E As RoutedEventArgs)
                    If Callbacks IsNot Nothing AndAlso Callbacks.OnOpenDetail IsNot Nothing Then
                        Callbacks.OnOpenDetail.Invoke(Entry.Id)
                    End If
                End Sub
            Menu.Items.Add(DetailItem)

            If Not State.IsSelf AndAlso Inst IsNot Nothing Then
                Dim ToggleItem As New MenuItem With {.Header = If(Inst.Enabled, "禁用插件", "启用插件")}
                ToggleItem.IsEnabled = Not State.IsBusy
                AddHandler ToggleItem.Click,
                    Sub(Sender As Object, E As RoutedEventArgs)
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnToggleEnable IsNot Nothing Then
                            Callbacks.OnToggleEnable.Invoke(State)
                        End If
                    End Sub
                Menu.Items.Add(ToggleItem)

                If State.CanRollback Then
                    Dim RollbackItem As New MenuItem With {.Header = "回滚到上一版本"}
                    RollbackItem.IsEnabled = Not State.IsBusy
                    AddHandler RollbackItem.Click,
                        Sub(Sender As Object, E As RoutedEventArgs)
                            If Callbacks IsNot Nothing AndAlso Callbacks.OnRollback IsNot Nothing Then
                                Callbacks.OnRollback.Invoke(State)
                            End If
                        End Sub
                    Menu.Items.Add(RollbackItem)
                End If
            End If

            If Not String.IsNullOrEmpty(Entry.Homepage) Then
                Dim HomeItem As New MenuItem With {.Header = "打开项目主页"}
                AddHandler HomeItem.Click,
                    Sub(Sender As Object, E As RoutedEventArgs)
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnOpenHomepage IsNot Nothing Then
                            Callbacks.OnOpenHomepage.Invoke(Entry.Homepage)
                        End If
                    End Sub
                Menu.Items.Add(HomeItem)
            End If

            If Not State.IsSelf AndAlso Inst IsNot Nothing Then
                Menu.Items.Add(New Separator())
                Dim UninstallItem As New MenuItem With {.Header = "卸载插件"}
                UninstallItem.IsEnabled = Not State.IsBusy
                UninstallItem.SetResourceReference(MenuItem.ForegroundProperty, "ColorBrushRedLight")
                AddHandler UninstallItem.Click,
                    Sub(Sender As Object, E As RoutedEventArgs)
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnUninstall IsNot Nothing Then
                            Callbacks.OnUninstall.Invoke(State)
                        End If
                    End Sub
                Menu.Items.Add(UninstallItem)
            End If

            AddHandler Menu.Closed,
                Sub(Sender As Object, E As RoutedEventArgs)
                    _overflowMenuOpen = False
                    _overflowClosedAtUtc = DateTime.UtcNow
                    _pressedCardId = ""
                End Sub
            _overflowMenuOpen = True
            _pressedCardId = ""
            Menu.PlacementTarget = Anchor
            Menu.Placement = PlacementMode.Bottom
            Menu.IsOpen = True
        End Sub

    End Module

End Namespace
