Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports PCL

Namespace PCLHarness.Market

    ''' <summary>插件独立详情视图：面包屑返回、大图标头部卡、兼容性体检、排版正文与元数据。</summary>
    Friend Module MarketDetailView

        Friend Function Build(State As MarketPluginCardState,
                              IsCompactWidth As Boolean,
                              Callbacks As MarketCardCallbacks,
                              OnBack As Action,
                              OnCopySha As Action(Of String),
                              ProgressBars As Dictionary(Of String, ProgressBar),
                              ProgressLabels As Dictionary(Of String, TextBlock)) As FrameworkElement
            Dim Entry = State.Entry
            Dim Latest = Entry.Latest
            Dim Root As New StackPanel()

            ' ---------- 顶栏面包屑 ----------
            Dim TopBar As New Grid With {.Margin = New Thickness(0, 0, 0, 12)}
            TopBar.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            TopBar.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            TopBar.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})

            Dim BackBtn = MarketUiKit.MakeActionButton("← 返回插件市场", False, False, 118)
            AddHandler BackBtn.Click,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    If OnBack IsNot Nothing Then OnBack()
                End Sub
            Grid.SetColumn(BackBtn, 0)
            TopBar.Children.Add(BackBtn)

            Dim RightTop As New StackPanel With {.Orientation = Orientation.Horizontal, .HorizontalAlignment = HorizontalAlignment.Right}
            If Not State.IsSelf Then
                Dim FavBtn = MarketUiKit.MakeFavoriteTextButton(State.IsFavorite, Not State.IsBusy,
                    Sub()
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnToggleFavorite IsNot Nothing Then
                            Callbacks.OnToggleFavorite.Invoke(Entry.Id)
                        End If
                    End Sub)
                RightTop.Children.Add(FavBtn)
            End If
            If Not String.IsNullOrEmpty(Entry.Homepage) Then
                Dim HomeBtn = MarketUiKit.MakeActionButton("项目主页 ↗", False, False, 92)
                HomeBtn.Margin = New Thickness(8, 0, 0, 0)
                AddHandler HomeBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnOpenHomepage IsNot Nothing Then
                            Callbacks.OnOpenHomepage.Invoke(Entry.Homepage)
                        End If
                    End Sub
                RightTop.Children.Add(HomeBtn)
            End If
            Grid.SetColumn(RightTop, 2)
            TopBar.Children.Add(RightTop)
            Root.Children.Add(TopBar)

            ' ---------- Hero 头部卡片 ----------
            Root.Children.Add(BuildHeroCard(State, IsCompactWidth, Callbacks, ProgressBars, ProgressLabels))

            ' ---------- 兼容性与完整性体检 ----------
            Root.Children.Add(BuildChecklistSection(State, IsCompactWidth, OnCopySha))

            ' ---------- 正文与侧边信息 ----------
            Root.Children.Add(BuildBodySection(State, IsCompactWidth, Callbacks))

            Return Root
        End Function

        Private Function BuildHeroCard(State As MarketPluginCardState,
                                       IsCompactWidth As Boolean,
                                       Callbacks As MarketCardCallbacks,
                                       ProgressBars As Dictionary(Of String, ProgressBar),
                                       ProgressLabels As Dictionary(Of String, TextBlock)) As MyCard
            Dim Entry = State.Entry
            Dim Latest = Entry.Latest
            Dim Card As New MyCard With {.Margin = New Thickness(0, 0, 0, 12)}
            Dim Outer As New StackPanel With {.Margin = New Thickness(20, 18, 20, 18)}
            Card.Children.Add(Outer)

            Dim HeroGrid As New Grid()
            If IsCompactWidth Then
                HeroGrid.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
                HeroGrid.RowDefinitions.Add(New RowDefinition With {.Height = GridLength.Auto})
            Else
                HeroGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                HeroGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            End If

            Dim LeftGrid As New Grid()
            LeftGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            LeftGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})

            Dim IconBadge = MarketUiKit.MakeIconBadge(Entry, 64, 34)
            IconBadge.Margin = New Thickness(0, 0, 16, 0)
            Grid.SetColumn(IconBadge, 0)
            LeftGrid.Children.Add(IconBadge)

            Dim Info As New StackPanel With {.VerticalAlignment = VerticalAlignment.Center}
            Grid.SetColumn(Info, 1)
            LeftGrid.Children.Add(Info)

            Dim TitleRow As New WrapPanel With {.VerticalAlignment = VerticalAlignment.Center}
            Dim NameText = MarketUiKit.MakeText(Entry.DisplayName, 18, "ColorBrush1", FontWeights.SemiBold, False)
            NameText.Margin = New Thickness(0, 0, 8, 0)
            TitleRow.Children.Add(NameText)
            Dim VerText = MarketUiKit.MakeText("v" & Latest.Version, 12.5, "ColorBrushGray2", Nothing, False)
            VerText.Margin = New Thickness(0, 2, 8, 0)
            TitleRow.Children.Add(VerText)

            If State.IsOfficial Then
                TitleRow.Children.Add(MarketUiKit.MakePill("官方", "primary"))
            ElseIf Entry.Featured Then
                TitleRow.Children.Add(MarketUiKit.MakePill("推荐", "primary"))
            End If
            If Not State.Compatible Then
                TitleRow.Children.Add(MarketUiKit.MakePill("不兼容当前启动器", "error"))
            ElseIf State.HasUpdate Then
                TitleRow.Children.Add(MarketUiKit.MakePill("可更新 v" & State.Installed.Version & " → v" & Latest.Version, "warning"))
            ElseIf State.Installed IsNot Nothing Then
                TitleRow.Children.Add(MarketUiKit.MakePill(If(State.Installed.Enabled, "已启用 · v", "已禁用 · v") & State.Installed.Version,
                                                           If(State.Installed.Enabled, "success", "neutral")))
            End If
            Info.Children.Add(TitleRow)

            Dim Summary = If(Not String.IsNullOrEmpty(Entry.Summary), Entry.Summary, "")
            If Summary <> "" Then
                Dim SumText = MarketUiKit.MakeText(Summary, 12.5, "ColorBrushGray2")
                SumText.Margin = New Thickness(0, 6, 0, 0)
                SumText.LineHeight = 19
                Info.Children.Add(SumText)
            End If

            Dim MetaParts As New List(Of String)()
            If Not String.IsNullOrEmpty(Entry.Author) Then MetaParts.Add("作者 " & Entry.Author)
            If Latest.Size > 0 Then MetaParts.Add(MarketText.FormatSize(Latest.Size))
            Dim Pub = MarketText.FormatDate(Latest.PublishedAt)
            If Pub <> "" Then MetaParts.Add("更新于 " & Pub)
            If Entry.HasDownloads Then MetaParts.Add("下载 " & Entry.Downloads.Value.ToString("N0", CultureInfo.InvariantCulture))
            If Not String.IsNullOrEmpty(Entry.License) Then MetaParts.Add(Entry.License)
            If MetaParts.Count > 0 Then
                Dim MetaText = MarketUiKit.MakeText(String.Join(" · ", MetaParts.ToArray()), 11.5, "ColorBrushGray3")
                MetaText.Margin = New Thickness(0, 6, 0, 0)
                Info.Children.Add(MetaText)
            End If

            If IsCompactWidth Then
                Grid.SetRow(LeftGrid, 0)
            Else
                Grid.SetColumn(LeftGrid, 0)
                LeftGrid.Margin = New Thickness(0, 0, 18, 0)
            End If
            HeroGrid.Children.Add(LeftGrid)

            ' 右侧动作按钮组
            Dim ActionPanel As New WrapPanel With {
                .Orientation = Orientation.Horizontal,
                .VerticalAlignment = VerticalAlignment.Center,
                .HorizontalAlignment = If(IsCompactWidth, HorizontalAlignment.Left, HorizontalAlignment.Right)
            }
            Dim PrimaryLabel = State.PrimaryText
            If State.PrimaryKind = MarketPrimaryAction.Install Then PrimaryLabel = "安装 v" & Latest.Version
            If State.PrimaryKind = MarketPrimaryAction.Update Then PrimaryLabel = "更新到 v" & Latest.Version

            Dim PrimaryBtn = MarketUiKit.MakeActionButton(PrimaryLabel, State.PrimaryHighlight, False, 92)
            PrimaryBtn.IsEnabled = State.PrimaryEnabled
            If Not String.IsNullOrEmpty(State.PrimaryTooltip) Then
                ToolTipService.SetToolTip(PrimaryBtn, State.PrimaryTooltip)
                ToolTipService.SetShowOnDisabled(PrimaryBtn, True)
            End If
            AddHandler PrimaryBtn.Click,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    If Callbacks IsNot Nothing AndAlso Callbacks.OnPrimaryAction IsNot Nothing Then
                        Callbacks.OnPrimaryAction.Invoke(State)
                    End If
                End Sub
            ActionPanel.Children.Add(PrimaryBtn)

            If Not State.IsSelf AndAlso State.Installed IsNot Nothing Then
                If State.HasUpdate Then
                    Dim ToggleBtn = MarketUiKit.MakeActionButton(If(State.Installed.Enabled, "禁用", "启用"), False, False, 64)
                    ToggleBtn.Margin = New Thickness(8, 0, 0, 0)
                    ToggleBtn.IsEnabled = Not State.IsBusy
                    AddHandler ToggleBtn.Click,
                        Sub(Sender As Object, E As MouseButtonEventArgs)
                            If Callbacks IsNot Nothing AndAlso Callbacks.OnToggleEnable IsNot Nothing Then
                                Callbacks.OnToggleEnable.Invoke(State)
                            End If
                        End Sub
                    ActionPanel.Children.Add(ToggleBtn)
                End If
                If State.CanRollback Then
                    Dim RollbackBtn = MarketUiKit.MakeActionButton("回滚", False, False, 64)
                    RollbackBtn.Margin = New Thickness(8, 0, 0, 0)
                    RollbackBtn.IsEnabled = Not State.IsBusy
                    AddHandler RollbackBtn.Click,
                        Sub(Sender As Object, E As MouseButtonEventArgs)
                            If Callbacks IsNot Nothing AndAlso Callbacks.OnRollback IsNot Nothing Then
                                Callbacks.OnRollback.Invoke(State)
                            End If
                        End Sub
                    ActionPanel.Children.Add(RollbackBtn)
                End If
                Dim UninstallBtn = MarketUiKit.MakeActionButton("卸载", False, True, 64)
                UninstallBtn.Margin = New Thickness(8, 0, 0, 0)
                UninstallBtn.IsEnabled = Not State.IsBusy
                AddHandler UninstallBtn.Click,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        If Callbacks IsNot Nothing AndAlso Callbacks.OnUninstall IsNot Nothing Then
                            Callbacks.OnUninstall.Invoke(State)
                        End If
                    End Sub
                ActionPanel.Children.Add(UninstallBtn)
            End If

            If IsCompactWidth Then
                ActionPanel.Margin = New Thickness(0, 14, 0, 0)
                Grid.SetRow(ActionPanel, 1)
            Else
                Grid.SetColumn(ActionPanel, 1)
            End If
            HeroGrid.Children.Add(ActionPanel)
            Outer.Children.Add(HeroGrid)

            If State.IsInstalling Then
                Dim ProgWrap As New StackPanel With {.Margin = New Thickness(0, 14, 0, 0)}
                Dim Pct = CInt(Math.Round(State.InstallProgress * 100))
                Dim ProgHead As New Grid()
                ProgHead.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                ProgHead.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
                ProgHead.Children.Add(MarketUiKit.MakeText("正在下载并校验安装包 SHA-256…", 11.5, "ColorBrushGray2", Nothing, False))
                Dim PctLabel = MarketUiKit.MakeText(Pct.ToString() & "%", 11.5, "ColorBrush1", FontWeights.SemiBold, False)
                Grid.SetColumn(PctLabel, 1)
                ProgHead.Children.Add(PctLabel)
                ProgWrap.Children.Add(ProgHead)

                Dim Bar As New ProgressBar With {
                    .Height = 7,
                    .Minimum = 0,
                    .Maximum = 100,
                    .Value = Pct,
                    .Margin = New Thickness(0, 5, 0, 0)
                }
                Bar.SetResourceReference(ProgressBar.ForegroundProperty, "ColorBrush1")
                Bar.SetResourceReference(ProgressBar.BackgroundProperty, "ColorBrush7")
                ProgWrap.Children.Add(Bar)
                Outer.Children.Add(ProgWrap)

                If ProgressBars IsNot Nothing Then ProgressBars(Entry.Id) = Bar
                If ProgressLabels IsNot Nothing Then ProgressLabels(Entry.Id) = PctLabel
            End If

            Return Card
        End Function

        Private Function BuildChecklistSection(State As MarketPluginCardState,
                                               IsCompactWidth As Boolean,
                                               OnCopySha As Action(Of String)) As FrameworkElement
            Dim Entry = State.Entry
            Dim Latest = Entry.Latest

            Dim LauncherCard = BuildCheckCard(
                "启动器版本",
                If(State.LauncherRange = "", "无限制", If(State.HostCompatible, "✓ 兼容", "✕ 不兼容")),
                If(State.LauncherRange = "", "未声明启动器版本限制", "要求 " & State.LauncherRange),
                If(String.IsNullOrEmpty(State.HostVersion), "无法读取当前启动器版本", "当前 PCL Harness v" & State.HostVersion),
                State.HostCompatible)

            Dim ApiCard = BuildCheckCard(
                "插件 API",
                If(State.ApiCompatible, "✓ 满足", "✕ 过低"),
                "要求 API v" & Latest.MinApiVersion.ToString(),
                "当前宿主 API v" & State.CurrentApiVersion.ToString(),
                State.ApiCompatible)

            Dim SigText = "安装后由宿主读取"
            If State.Installed IsNot Nothing Then
                Dim Sig = HostCompat.SignatureStatus(State.Installed)
                SigText = If(Sig >= 0, "宿主签名：" & HostCompat.SignatureText(Sig), "旧宿主不支持签名读取")
            End If
            Dim ShaDisplay = If(Latest.HasHash,
                                Latest.Sha256.Substring(0, 14) & "…" & Latest.Sha256.Substring(Latest.Sha256.Length - 8),
                                "索引未提供 SHA-256")
            Dim IntegrityCard = BuildIntegrityCard(ShaDisplay, SigText, Latest.HasHash,
                Sub()
                    If Latest.HasHash AndAlso OnCopySha IsNot Nothing Then OnCopySha(Latest.Sha256)
                End Sub)

            If IsCompactWidth Then
                Dim Stack As New StackPanel With {.Margin = New Thickness(0, 0, 0, 12)}
                LauncherCard.Margin = New Thickness(0, 0, 0, 8)
                ApiCard.Margin = New Thickness(0, 0, 0, 8)
                IntegrityCard.Margin = New Thickness(0)
                Stack.Children.Add(LauncherCard)
                Stack.Children.Add(ApiCard)
                Stack.Children.Add(IntegrityCard)
                Return Stack
            End If

            Dim GridRow As New Grid With {.Margin = New Thickness(0, 0, 0, 12)}
            GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(10)})
            GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(10)})
            GridRow.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})

            Grid.SetColumn(LauncherCard, 0)
            Grid.SetColumn(ApiCard, 2)
            Grid.SetColumn(IntegrityCard, 4)
            GridRow.Children.Add(LauncherCard)
            GridRow.Children.Add(ApiCard)
            GridRow.Children.Add(IntegrityCard)
            Return GridRow
        End Function

        Private Function BuildCheckCard(Title As String,
                                        BadgeText As String,
                                        MainLine As String,
                                        SubLine As String,
                                        IsOk As Boolean) As MyCard
            Dim Card As New MyCard With {.Margin = New Thickness(0)}
            Dim Panel As New StackPanel With {.Margin = New Thickness(15, 12, 15, 12)}
            Card.Children.Add(Panel)

            Dim Head As New Grid()
            Head.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Head.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Head.Children.Add(MarketUiKit.MakeText(Title, 11, "ColorBrushGray3", Nothing, False))
            Dim Status = MarketUiKit.MakeText(BadgeText, 11, If(IsOk, "ColorBrush2", "ColorBrushRedLight"), FontWeights.SemiBold, False)
            Grid.SetColumn(Status, 1)
            Head.Children.Add(Status)
            Panel.Children.Add(Head)

            Dim Main = MarketUiKit.MakeText(MainLine, 12.5, "ColorBrush1", FontWeights.Medium)
            Main.Margin = New Thickness(0, 5, 0, 0)
            Panel.Children.Add(Main)

            Dim SubText = MarketUiKit.MakeText(SubLine, 11, "ColorBrushGray2")
            SubText.Margin = New Thickness(0, 3, 0, 0)
            Panel.Children.Add(SubText)
            Return Card
        End Function

        Private Function BuildIntegrityCard(ShaText As String,
                                            SigLine As String,
                                            HasHash As Boolean,
                                            OnCopy As Action) As MyCard
            Dim Card As New MyCard With {.Margin = New Thickness(0)}
            Dim Panel As New StackPanel With {.Margin = New Thickness(15, 12, 15, 12)}
            Card.Children.Add(Panel)

            Dim Head As New Grid()
            Head.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Head.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Head.Children.Add(MarketUiKit.MakeText("完整性校验", 11, "ColorBrushGray3", Nothing, False))

            If HasHash Then
                Dim CopyLink As New TextBlock With {
                    .Text = "复制 SHA-256",
                    .FontSize = 11,
                    .Cursor = Cursors.Hand,
                    .TextDecorations = TextDecorations.Underline,
                    .Tag = "interactive"
                }
                CopyLink.SetResourceReference(TextBlock.ForegroundProperty, "ColorBrush8")
                AddHandler CopyLink.MouseLeftButtonUp,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        E.Handled = True
                        If OnCopy IsNot Nothing Then OnCopy()
                    End Sub
                Grid.SetColumn(CopyLink, 1)
                Head.Children.Add(CopyLink)
            End If
            Panel.Children.Add(Head)

            Dim HashLabel = MarketUiKit.MakeText(ShaText, 11.5, If(HasHash, "ColorBrush1", "ColorBrushRedLight"), FontWeights.Medium, False)
            HashLabel.FontFamily = New FontFamily("Consolas, Microsoft YaHei")
            HashLabel.TextTrimming = TextTrimming.CharacterEllipsis
            HashLabel.Margin = New Thickness(0, 6, 0, 0)
            Panel.Children.Add(HashLabel)

            Dim SubText = MarketUiKit.MakeText(SigLine, 11, "ColorBrushGray2")
            SubText.Margin = New Thickness(0, 3, 0, 0)
            Panel.Children.Add(SubText)
            Return Card
        End Function

        Private Function BuildBodySection(State As MarketPluginCardState,
                                          IsCompactWidth As Boolean,
                                          Callbacks As MarketCardCallbacks) As FrameworkElement
            Dim Entry = State.Entry
            Dim Latest = Entry.Latest

            Dim LeftCol As New StackPanel()
            Dim DescCard As New MyCard With {.Margin = New Thickness(0, 0, 0, 12)}
            Dim DescStack As New StackPanel With {.Margin = New Thickness(18, 14, 18, 16)}
            Dim DescTitle = MarketUiKit.MakeText("插件介绍", 14, "ColorBrush1", FontWeights.SemiBold, False)
            DescTitle.Margin = New Thickness(0, 0, 0, 10)
            DescStack.Children.Add(DescTitle)
            DescStack.Children.Add(MarketUiKit.BuildFormattedDescription(If(Not String.IsNullOrEmpty(Entry.Description), Entry.Description, Entry.Summary)))
            DescCard.Children.Add(DescStack)
            LeftCol.Children.Add(DescCard)

            If Not String.IsNullOrEmpty(Latest.Notes) Then
                Dim NotesCard As New MyCard With {.Margin = New Thickness(0, 0, 0, 12)}
                Dim NotesStack As New StackPanel With {.Margin = New Thickness(18, 14, 18, 16)}
                Dim NotesHead As New Grid With {.Margin = New Thickness(0, 0, 0, 8)}
                NotesHead.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                NotesHead.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
                NotesHead.Children.Add(MarketUiKit.MakeText("更新说明", 14, "ColorBrush1", FontWeights.SemiBold, False))
                Dim Pub = MarketText.FormatDate(Latest.PublishedAt)
                Dim Meta = MarketUiKit.MakeText("v" & Latest.Version & If(Pub <> "", " · " & Pub, ""), 11, "ColorBrushGray3", Nothing, False)
                Meta.VerticalAlignment = VerticalAlignment.Center
                Grid.SetColumn(Meta, 1)
                NotesHead.Children.Add(Meta)
                NotesStack.Children.Add(NotesHead)
                Dim Body = MarketUiKit.MakeText(Latest.Notes, 12, "ColorBrushGray2")
                Body.LineHeight = 19
                NotesStack.Children.Add(Body)
                NotesCard.Children.Add(NotesStack)
                LeftCol.Children.Add(NotesCard)
            End If

            ' 右侧：插件信息 + 安全提示
            Dim RightCol As New StackPanel()
            Dim InfoCard As New MyCard With {.Margin = New Thickness(0, 0, 0, 12)}
            Dim InfoStack As New StackPanel With {.Margin = New Thickness(16, 14, 16, 14)}
            Dim InfoTitle = MarketUiKit.MakeText("插件信息", 14, "ColorBrush1", FontWeights.SemiBold, False)
            InfoTitle.Margin = New Thickness(0, 0, 0, 10)
            InfoStack.Children.Add(InfoTitle)

            InfoStack.Children.Add(BuildInfoRow("插件 ID", Entry.Id, True))
            InfoStack.Children.Add(BuildInfoRow("最新版本", "v" & Latest.Version))
            Dim LocalState = "未安装"
            If State.Installed IsNot Nothing Then
                LocalState = "v" & State.Installed.Version & If(State.Installed.Enabled, "（已启用）", "（已禁用）")
            End If
            InfoStack.Children.Add(BuildInfoRow("本地状态", LocalState))
            If Latest.Size > 0 Then InfoStack.Children.Add(BuildInfoRow("包体积", MarketText.FormatSize(Latest.Size)))
            Dim PubDate = MarketText.FormatDate(Latest.PublishedAt)
            If PubDate <> "" Then InfoStack.Children.Add(BuildInfoRow("发布日期", PubDate))
            If Not String.IsNullOrEmpty(Entry.License) Then InfoStack.Children.Add(BuildInfoRow("许可证", Entry.License))

            If Entry.Tags IsNot Nothing AndAlso Entry.Tags.Count > 0 Then
                Dim Divider As New Border With {.Height = 1, .Margin = New Thickness(0, 6, 0, 10), .Opacity = 0.65}
                Divider.SetResourceReference(Border.BackgroundProperty, "ColorBrush6")
                InfoStack.Children.Add(Divider)
                Dim TagWrap As New WrapPanel()
                For Each TagName In Entry.Tags
                    Dim TargetTag = TagName
                    TagWrap.Children.Add(MarketUiKit.MakeTagChip("#" & TargetTag, False,
                        Sub()
                            If Callbacks IsNot Nothing AndAlso Callbacks.OnTagClick IsNot Nothing Then
                                Callbacks.OnTagClick.Invoke(TargetTag)
                            End If
                        End Sub))
                Next
                InfoStack.Children.Add(TagWrap)
            End If

            InfoCard.Children.Add(InfoStack)
            RightCol.Children.Add(InfoCard)

            Dim SecCard As New MyCard With {.Margin = New Thickness(0, 0, 0, 12)}
            Dim SecStack As New StackPanel With {.Margin = New Thickness(16, 14, 16, 14)}
            Dim SecTitle = MarketUiKit.MakeText("安全提示", 13.5, "ColorBrush1", FontWeights.SemiBold, False)
            SecTitle.Margin = New Thickness(0, 0, 0, 6)
            SecStack.Children.Add(SecTitle)
            Dim SecBody = MarketUiKit.MakeText("SHA-256 仅确保安装包字节与索引一致；启用插件会运行其 .NET 代码。涉及中/高风险权限时，启动器会要求在「插件」页手动确认信任。", 11.5, "ColorBrushGray2")
            SecBody.LineHeight = 18
            SecStack.Children.Add(SecBody)
            SecCard.Children.Add(SecStack)
            RightCol.Children.Add(SecCard)

            If IsCompactWidth Then
                Dim Stack As New StackPanel()
                Stack.Children.Add(LeftCol)
                Stack.Children.Add(RightCol)
                Return Stack
            End If

            Dim BodyGrid As New Grid()
            BodyGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(2, GridUnitType.Star)})
            BodyGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(12)})
            BodyGrid.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Grid.SetColumn(LeftCol, 0)
            Grid.SetColumn(RightCol, 2)
            BodyGrid.Children.Add(LeftCol)
            BodyGrid.Children.Add(RightCol)
            Return BodyGrid
        End Function

        Private Function BuildInfoRow(Label As String, Value As String, Optional Mono As Boolean = False) As Grid
            Dim Row As New Grid With {.Margin = New Thickness(0, 0, 0, 7)}
            Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = GridLength.Auto})
            Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
            Dim Left = MarketUiKit.MakeText(Label, 11.5, "ColorBrushGray3", Nothing, False)
            Left.Margin = New Thickness(0, 0, 12, 0)
            Grid.SetColumn(Left, 0)
            Row.Children.Add(Left)
            Dim Right = MarketUiKit.MakeText(Value, 11.5, "ColorBrush1")
            Right.TextAlignment = TextAlignment.Right
            If Mono Then Right.FontFamily = New FontFamily("Consolas, Microsoft YaHei")
            Grid.SetColumn(Right, 1)
            Row.Children.Add(Right)
            Return Row
        End Function

    End Module

End Namespace
