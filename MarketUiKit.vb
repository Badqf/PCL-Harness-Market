Imports System
Imports System.Collections.Generic
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Controls.Primitives
Imports System.Windows.Data
Imports System.Windows.Documents
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Windows.Media.Animation
Imports System.Windows.Media.Media3D
Imports System.Windows.Shapes
Imports PCL

Namespace PCLHarness.Market

    ''' <summary>插件市场 UI 组件工具库：统一使用 PCL 动态画刷以适配深浅色与自定义主题。</summary>
    Friend Module MarketUiKit

        ' 24x24 填充风格矢量图标预设（避免 stroke/line 缩放失真，在大图标下保持利落）
        Private Const IconDownload As String =
            "M955 610h-59c-15 0-29 13-29 29v196c0 15-13 29-29 29h-649c-15 0-29-13-29-29v-196c0-15-13-29-29-29h-59c-15 0-29 13-29 29V905c0 43 35 78 78 78h787c43 0 78-35 78-78V640c0-15-13-29-29-29zM492 740c11 11 29 11 41 0l265-265c11-11 11-29 0-41l-41-41c-11-11-29-11-41 0l-110 110c-11 11-33 3-33-13V68C571 53 555 39 541 39h-59c-15 0-29 13-29 29v417c0 17-21 25-33 13l-110-110c-11-11-29-11-41 0L226 433c-11 11-11 29 0 41L492 740z"

        Private Const IconLink As String =
            "M512 817c-48.601 0-88-39.399-88-88s39.399-88 88-88 88 39.399 88 88-39.399 88-88 88zM237.671 565.74C308.335 474.58 397.369 429 504.774 429c118.433 0 214.225 55.421 287.377 166.264l-53.407 30.369c-13.84 7.87-31.362 4.367-41.114-8.219-50.291-64.911-114.577-97.367-192.856-97.367-86.851 0-156.835 40.318-209.95 120.953l-47.995-28.02c-15.263-8.91-20.412-28.507-11.502-43.77a32 32 0 0 1 2.344-3.47zM107.691 419.47C205.24 278.491 337.805 208 505.379 208c178.77 0 317.694 80.224 416.772 240.672l-56.54 31.73c-13.686 7.68-30.922 4.303-40.697-7.975C735.581 360.213 629.07 303.009 505.38 300.815 373.997 298.485 261.637 362.88 168.3 494l-50.116-28.505c-15.362-8.738-20.732-28.275-11.994-43.637a32 32 0 0 1 1.5-2.387z"

        Private Const IconChat As String =
            "M20,3 H4 C2.9,3 2,3.9 2,5 V21 L6,17 H20 C21.1,17 22,16.1 22,15 V5 C22,3.9 21.1,3 20,3 Z M7,9 H17 V11 H7 Z M7,13 H13 V15 H7 Z M7,5.5 H17 V7.5 H7 Z"

        Private Const IconSpark As String =
            "M12,2 L14.4,8.6 L21,11 L14.4,13.4 L12,20 L9.6,13.4 L3,11 L9.6,8.6 Z M19,15.5 L19.9,17.9 L22.3,18.8 L19.9,19.7 L19,22.1 L18.1,19.7 L15.7,18.8 L18.1,17.9 Z M5.5,3 L6.2,4.8 L8,5.5 L6.2,6.2 L5.5,8 L4.8,6.2 L3,5.5 L4.8,4.8 Z"

        Private Const IconTool As String =
            "M22.7,19 L13.6,9.9 C14.5,7.6 14,4.9 12.1,3 C10.1,1 7.1,0.6 4.7,1.7 L9,6 L6,9 L1.6,4.7 C0.4,7.1 0.9,10.1 2.9,12.1 C4.8,14 7.5,14.5 9.8,13.6 L18.9,22.7 C19.3,23.1 19.9,23.1 20.3,22.7 L22.6,20.4 C23.1,20 23.1,19.4 22.7,19 Z"

        Private Const IconPlugin As String =
            "M20.5,11 H19 V7 C19,5.9 18.1,5 17,5 H13 V3.5 C13,2.12 11.88,1 10.5,1 C9.12,1 8,2.12 8,3.5 V5 H4 C2.9,5 2,5.9 2,7 V10.8 H3.5 C5,10.8 6.2,12 6.2,13.5 C6.2,15 5,16.2 3.5,16.2 H2 V20 C2,21.1 2.9,22 4,22 H7.8 V20.5 C7.8,19 9,17.8 10.5,17.8 C12,17.8 13.2,19 13.2,20.5 V22 H17 C18.1,22 19,21.1 19,20 V16 H20.5 C21.88,16 23,14.88 23,13.5 C23,12.12 21.88,11 20.5,11 Z"

        Private Const IconPlay As String =
            "M8,5.14 V18.86 L19,12 Z"

        Private Const IconPause As String =
            "M6.5,5 H10.5 V19 H6.5 Z M13.5,5 H17.5 V19 H13.5 Z"

        Private Const IconRefresh As String =
            "M17.65,6.35 C16.2,4.9 14.21,4 12,4 C7.58,4 4.01,7.58 4.01,12 C4.01,16.42 7.58,20 12,20 C15.73,20 18.84,17.45 19.73,14 H17.65 C16.83,16.33 14.61,18 12,18 C8.69,18 6,15.31 6,12 C6,8.69 8.69,6 12,6 C13.66,6 15.14,6.69 16.22,7.78 L13,11 H20 V4 Z"

        Private Const IconStarFilled As String =
            "M12,17.27 L18.18,21 L16.54,13.97 L22,9.24 L14.81,8.63 L12,2 L9.19,8.63 L2,9.24 L7.46,13.97 L5.82,21 Z"

        Private Const IconStarOutline As String =
            "M22,9.24 L14.81,8.62 L12,2 L9.19,8.63 L2,9.24 L7.46,13.97 L5.82,21 L12,17.27 L18.18,21 L16.55,13.97 L22,9.24 Z M12,15.4 L8.24,17.67 L9.24,13.39 L5.92,10.51 L10.3,10.13 L12,6.1 L13.71,10.14 L18.09,10.52 L14.77,13.4 L15.77,17.68 L12,15.4 Z"

        Friend Function MakeText(Content As String,
                                 Size As Double,
                                 Optional ColorKey As String = "ColorBrush1",
                                 Optional Weight As FontWeight? = Nothing,
                                 Optional Wrap As Boolean = True) As TextBlock
            Dim Value As New TextBlock With {
                .Text = If(Content, ""),
                .FontSize = Size,
                .TextWrapping = If(Wrap, TextWrapping.Wrap, TextWrapping.NoWrap)
            }
            If Weight.HasValue Then Value.FontWeight = Weight.Value
            If Not String.IsNullOrEmpty(ColorKey) Then Value.SetResourceReference(TextBlock.ForegroundProperty, ColorKey)
            Return Value
        End Function

        Friend Function MakePill(Text As String, Tone As String) As Border
            Dim BgKey = "ColorBrush7"
            Dim BorderKey = "ColorBrush6"
            Dim FgKey = "ColorBrushGray2"

            Select Case If(Tone, "neutral").ToLowerInvariant()
                Case "primary"
                    BgKey = "ColorBrush7"
                    BorderKey = "ColorBrush5"
                    FgKey = "ColorBrush1"
                Case "success"
                    BgKey = "ColorBrush7"
                    BorderKey = "ColorBrush4"
                    FgKey = "ColorBrush2"
                Case "warning"
                    BgKey = "ColorBrush7"
                    BorderKey = "ColorBrush4"
                    FgKey = "ColorBrush4"
                Case "error"
                    BgKey = "ColorBrushRedBack"
                    BorderKey = "ColorBrushRedLight"
                    FgKey = "ColorBrushRedLight"
            End Select

            Dim Pill As New Border With {
                .CornerRadius = New CornerRadius(5),
                .BorderThickness = New Thickness(1),
                .Padding = New Thickness(6, 2, 6, 2),
                .Margin = New Thickness(0, 0, 5, 0),
                .VerticalAlignment = VerticalAlignment.Center
            }
            Pill.SetResourceReference(Border.BackgroundProperty, BgKey)
            Pill.SetResourceReference(Border.BorderBrushProperty, BorderKey)

            Dim Label = MakeText(Text, 10.5, FgKey, FontWeights.Medium, False)
            Label.VerticalAlignment = VerticalAlignment.Center
            Pill.Child = Label
            Return Pill
        End Function

        Friend Function MakeTagChip(Label As String, Active As Boolean, OnClick As Action) As Border
            Dim Chip As New Border With {
                .CornerRadius = New CornerRadius(10),
                .BorderThickness = New Thickness(1),
                .Padding = New Thickness(8, 3, 8, 3),
                .Margin = New Thickness(0, 0, 6, 4),
                .Cursor = Cursors.Hand,
                .Tag = "interactive"
            }
            If Active Then
                Chip.SetResourceReference(Border.BackgroundProperty, "ColorBrush6")
                Chip.SetResourceReference(Border.BorderBrushProperty, "ColorBrush3")
            Else
                Chip.SetResourceReference(Border.BackgroundProperty, "ColorBrush7")
                Chip.SetResourceReference(Border.BorderBrushProperty, "ColorBrush6")
            End If

            Dim Text = MakeText(Label, 11, If(Active, "ColorBrush1", "ColorBrushGray2"), If(Active, FontWeights.Medium, FontWeights.Normal), False)
            Text.VerticalAlignment = VerticalAlignment.Center
            Chip.Child = Text

            If OnClick IsNot Nothing Then
                AddHandler Chip.MouseLeftButtonUp,
                    Sub(Sender As Object, E As MouseButtonEventArgs)
                        E.Handled = True
                        OnClick()
                    End Sub
            End If
            Return Chip
        End Function

        Friend Function MakeIconBadge(Entry As MarketPluginEntry, BoxSize As Double, GlyphSize As Double) As Border
            Dim Outer As New Border With {
                .Width = BoxSize,
                .Height = BoxSize,
                .CornerRadius = New CornerRadius(If(BoxSize >= 60, 14, 12)),
                .BorderThickness = New Thickness(1),
                .VerticalAlignment = VerticalAlignment.Top,
                .HorizontalAlignment = HorizontalAlignment.Left
            }
            Outer.SetResourceReference(Border.BackgroundProperty, "ColorBrush7")
            Outer.SetResourceReference(Border.BorderBrushProperty, "ColorBrush6")

            Dim DataKey = ResolveIconGeometry(Entry)
            Dim Geo As Geometry = Nothing
            Try
                Geo = Geometry.Parse(DataKey.GeometryData)
            Catch
                Geo = Geometry.Parse(IconPlugin)
            End Try

            Dim Glyph As New System.Windows.Shapes.Path With {
                .Data = Geo,
                .Width = GlyphSize,
                .Height = GlyphSize,
                .Stretch = Stretch.Uniform,
                .HorizontalAlignment = HorizontalAlignment.Center,
                .VerticalAlignment = VerticalAlignment.Center,
                .SnapsToDevicePixels = True
            }
            Glyph.SetResourceReference(Shape.FillProperty, DataKey.BrushKey)
            Outer.Child = Glyph
            Return Outer
        End Function

        Private Structure ResolvedIcon
            Public GeometryData As String
            Public BrushKey As String
        End Structure

        Private Function ResolveIconGeometry(Entry As MarketPluginEntry) As ResolvedIcon
            Dim IconVal = If(Entry Is Nothing, "", If(Entry.Icon, "").Trim())
            If IconVal.Length > 1 AndAlso (IconVal.StartsWith("M") OrElse IconVal.StartsWith("m")) Then
                Return New ResolvedIcon With {.GeometryData = IconVal, .BrushKey = "ColorBrush1"}
            End If

            Dim Preset = IconVal.ToLowerInvariant()
            If Preset = "" AndAlso Entry IsNot Nothing Then
                Dim IdLower = If(Entry.Id, "").ToLowerInvariant()
                If IdLower.Contains("download") Then
                    Preset = "download"
                ElseIf IdLower.Contains("link") Then
                    Preset = "link"
                ElseIf IdLower.Contains("plus") OrElse IdLower.Contains("pro") Then
                    Preset = "spark"
                ElseIf IdLower.Contains("chat") OrElse IdLower.Contains("ai") Then
                    Preset = "chat"
                ElseIf Entry.Tags IsNot Nothing Then
                    If Entry.Tags.Any(Function(T) T.Contains("下载")) Then
                        Preset = "download"
                    ElseIf Entry.Tags.Any(Function(T) T.Contains("联机")) Then
                        Preset = "link"
                    ElseIf Entry.Tags.Any(Function(T) String.Equals(T, "AI", StringComparison.OrdinalIgnoreCase) OrElse T.Contains("聊天")) Then
                        Preset = "chat"
                    ElseIf Entry.Tags.Any(Function(T) T.Contains("工具")) Then
                        Preset = "tool"
                    End If
                End If
            End If

            Select Case Preset
                Case "download"
                    Return New ResolvedIcon With {.GeometryData = IconDownload, .BrushKey = "ColorBrush1"}
                Case "link"
                    Return New ResolvedIcon With {.GeometryData = IconLink, .BrushKey = "ColorBrush2"}
                Case "chat"
                    Return New ResolvedIcon With {.GeometryData = IconChat, .BrushKey = "ColorBrush3"}
                Case "spark"
                    Return New ResolvedIcon With {.GeometryData = IconSpark, .BrushKey = "ColorBrush4"}
                Case "tool"
                    Return New ResolvedIcon With {.GeometryData = IconTool, .BrushKey = "ColorBrush2"}
                Case Else
                    Return New ResolvedIcon With {.GeometryData = IconPlugin, .BrushKey = "ColorBrush1"}
            End Select
        End Function

        Friend Function MakeActionButton(Text As String,
                                         Highlight As Boolean,
                                         Danger As Boolean,
                                         Optional MinWidth As Double = 72) As MyButton
            Dim Value As New MyButton With {
                .Text = Text,
                .Height = 30,
                .MinWidth = MinWidth,
                .Padding = New Thickness(12, 0, 12, 0),
                .VerticalAlignment = VerticalAlignment.Center
            }
            If Danger Then
                Value.ColorType = MyButton.ColorState.Red
            ElseIf Highlight Then
                Value.ColorType = MyButton.ColorState.Highlight
            End If
            Return Value
        End Function

        Friend Function MakeCompactIconButton(Glyph As String,
                                              Tip As String,
                                              Optional Highlight As Boolean = False,
                                              Optional Danger As Boolean = False) As MyButton
            Dim Value As New MyButton With {
                .Text = Glyph,
                .Width = 32,
                .MinWidth = 32,
                .Height = 30,
                .Padding = New Thickness(0),
                .VerticalAlignment = VerticalAlignment.Center
            }
            If Danger Then
                Value.ColorType = MyButton.ColorState.Red
            ElseIf Highlight Then
                Value.ColorType = MyButton.ColorState.Highlight
            End If
            ToolTipService.SetToolTip(Value, Tip)
            ToolTipService.SetShowOnDisabled(Value, True)
            Return Value
        End Function

        Friend Function MakeEnableIconButton(Tip As String, Enabled As Boolean, OnClick As Action) As MyButton
            Return MakeVectorActionButton(IconPlay, Tip, True, Enabled, OnClick)
        End Function

        Friend Function MakeDisableIconButton(Tip As String, Enabled As Boolean, OnClick As Action) As MyButton
            Return MakeVectorActionButton(IconPause, Tip, False, Enabled, OnClick)
        End Function

        Friend Function MakeRefreshIconButton(Tip As String, OnClick As Action) As MyButton
            Return MakeVectorActionButton(IconRefresh, Tip, False, True, OnClick, 15)
        End Function

        Friend Function MakeFavoriteIconButton(IsFavorite As Boolean, Enabled As Boolean, OnClick As Action) As MyButton
            Return MakeVectorActionButton(If(IsFavorite, IconStarFilled, IconStarOutline),
                                          If(IsFavorite, "取消收藏", "收藏"),
                                          IsFavorite, Enabled, OnClick, 14)
        End Function

        Friend Function MakeFavoriteTextButton(IsFavorite As Boolean, Enabled As Boolean, OnClick As Action) As MyButton
            Dim Btn As New MyButton With {
                .Height = 30,
                .MinWidth = 82,
                .Padding = New Thickness(12, 0, 12, 0),
                .VerticalAlignment = VerticalAlignment.Center,
                .IsEnabled = Enabled
            }
            If IsFavorite Then Btn.ColorType = MyButton.ColorState.Highlight

            Dim Glyph As New System.Windows.Shapes.Path With {
                .Data = Geometry.Parse(If(IsFavorite, IconStarFilled, IconStarOutline)),
                .Width = 13,
                .Height = 13,
                .Stretch = Stretch.Uniform,
                .VerticalAlignment = VerticalAlignment.Center,
                .SnapsToDevicePixels = True
            }
            Glyph.SetBinding(Shape.FillProperty, New Binding("Foreground") With {
                .RelativeSource = New RelativeSource(RelativeSourceMode.FindAncestor, GetType(TextBlock), 1)
            })
            Btn.Inlines.Add(New InlineUIContainer(Glyph) With {.BaselineAlignment = BaselineAlignment.Center})
            Btn.Inlines.Add(New Run(" " & If(IsFavorite, "已收藏", "收藏")))

            AddHandler Btn.Click,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    E.Handled = True
                    If OnClick IsNot Nothing Then OnClick()
                End Sub

            Return Btn
        End Function

        Friend Function MakeVectorActionButton(PathData As String,
                                               Tip As String,
                                               Highlight As Boolean,
                                               Enabled As Boolean,
                                               OnClick As Action,
                                               Optional GlyphSize As Double = 12) As MyButton
            Dim Btn As New MyButton With {
                .Width = 32,
                .MinWidth = 32,
                .Height = 30,
                .Padding = New Thickness(0),
                .VerticalAlignment = VerticalAlignment.Center,
                .IsEnabled = Enabled
            }
            If Highlight Then Btn.ColorType = MyButton.ColorState.Highlight

            Dim Glyph As New System.Windows.Shapes.Path With {
                .Data = Geometry.Parse(PathData),
                .Width = GlyphSize,
                .Height = GlyphSize,
                .Stretch = Stretch.Uniform,
                .VerticalAlignment = VerticalAlignment.Center,
                .SnapsToDevicePixels = True
            }
            Glyph.SetBinding(Shape.FillProperty, New Binding("Foreground") With {
                .RelativeSource = New RelativeSource(RelativeSourceMode.FindAncestor, GetType(TextBlock), 1)
            })
            Btn.Inlines.Add(New InlineUIContainer(Glyph) With {.BaselineAlignment = BaselineAlignment.Center})

            AddHandler Btn.Click,
                Sub(Sender As Object, E As MouseButtonEventArgs)
                    E.Handled = True
                    If OnClick IsNot Nothing Then OnClick()
                End Sub

            ToolTipService.SetToolTip(Btn, Tip)
            ToolTipService.SetShowOnDisabled(Btn, True)
            Return Btn
        End Function

        ''' <summary>
        ''' 安全判断鼠标点击是否落在交互子控件内。
        ''' 注意：不能直接对 e.OriginalSource 调用 Visual.IsAncestorOf（文本节点 Run 是 FrameworkContentElement，会抛 InvalidOperationException）。
        ''' </summary>
        Friend Function IsClickInsideInteractiveChild(OriginalSource As Object, Root As DependencyObject) As Boolean
            Dim Current = TryCast(OriginalSource, DependencyObject)
            While Current IsNot Nothing AndAlso Not Object.ReferenceEquals(Current, Root)
                If TypeOf Current Is MyButton OrElse
                   TypeOf Current Is MyIconButton OrElse
                   TypeOf Current Is ButtonBase OrElse
                   TypeOf Current Is TextBox OrElse
                   TypeOf Current Is ComboBox OrElse
                   TypeOf Current Is MenuItem Then
                    Return True
                End If
                Dim Element = TryCast(Current, FrameworkElement)
                If Element IsNot Nothing AndAlso Object.Equals(Element.Tag, "interactive") Then
                    Return True
                End If
                Current = GetParentSafe(Current)
            End While
            Return False
        End Function

        ''' <summary>视图切换时的平滑位移淡入动画。</summary>
        Friend Sub AnimateSlideFadeIn(Target As UIElement,
                                      Optional OffsetY As Double = 16,
                                      Optional DurationMs As Integer = 190)
            If Target Is Nothing Then Return
            Try
                Dim Trans As New TranslateTransform(0, OffsetY)
                Target.RenderTransform = Trans
                Target.Opacity = 0
                Dim Dur As New Duration(TimeSpan.FromMilliseconds(DurationMs))
                Dim Ease As New CubicEase With {.EasingMode = EasingMode.EaseOut}
                Target.BeginAnimation(UIElement.OpacityProperty, New DoubleAnimation(0.0, 1.0, Dur) With {.EasingFunction = Ease})
                Trans.BeginAnimation(TranslateTransform.YProperty, New DoubleAnimation(OffsetY, 0.0, Dur) With {.EasingFunction = Ease})
            Catch
                Target.Opacity = 1
            End Try
        End Sub

        ''' <summary>向上查找宿主滚动容器并回到顶部。</summary>
        Friend Sub ScrollParentToTop(Element As DependencyObject)
            Dim Current = GetParentSafe(Element)
            While Current IsNot Nothing
                Dim Viewer = TryCast(Current, ScrollViewer)
                If Viewer IsNot Nothing Then
                    Try
                        Viewer.ScrollToTop()
                    Catch
                    End Try
                    Return
                End If
                Current = GetParentSafe(Current)
            End While
        End Sub

        Private Function GetParentSafe(Node As DependencyObject) As DependencyObject
            If Node Is Nothing Then Return Nothing
            If TypeOf Node Is Visual OrElse TypeOf Node Is Visual3D Then
                Dim VisualParent = VisualTreeHelper.GetParent(Node)
                If VisualParent IsNot Nothing Then Return VisualParent
            End If
            If TypeOf Node Is FrameworkContentElement Then
                Return LogicalTreeHelper.GetParent(Node)
            End If
            If TypeOf Node Is FrameworkElement Then
                Return DirectCast(Node, FrameworkElement).Parent
            End If
            Return Nothing
        End Function

        ''' <summary>把纯文本描述按空行分段，并将 "- " 列表渲染为项目符号。</summary>
        Friend Function BuildFormattedDescription(Text As String) As StackPanel
            Dim Panel As New StackPanel()
            If String.IsNullOrWhiteSpace(Text) Then
                Panel.Children.Add(MakeText("暂无详细介绍。", 12, "ColorBrushGray3"))
                Return Panel
            End If

            Dim Normalized = Text.Replace(vbCrLf, vbLf).Replace(vbCr, vbLf)
            Dim Blocks = Normalized.Split(New String() {vbLf & vbLf}, StringSplitOptions.RemoveEmptyEntries)
            For I = 0 To Blocks.Length - 1
                Dim Block = Blocks(I).Trim()
                If Block.Length = 0 Then Continue For
                Dim Lines = Block.Split(New String() {vbLf}, StringSplitOptions.RemoveEmptyEntries).Select(Function(L) L.Trim()).Where(Function(L) L.Length > 0).ToArray()
                Dim TopMargin = If(I = 0, 0, 10)

                If Lines.Length > 0 AndAlso Lines.All(Function(L) L.StartsWith("- ")) Then
                    Dim ListStack As New StackPanel With {.Margin = New Thickness(0, TopMargin, 0, 0)}
                    For Each Line In Lines
                        Dim Row As New Grid With {.Margin = New Thickness(2, 0, 0, 4)}
                        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(14)})
                        Row.ColumnDefinitions.Add(New ColumnDefinition With {.Width = New GridLength(1, GridUnitType.Star)})
                        Dim Bullet = MakeText("•", 12, "ColorBrushGray3", FontWeights.Bold, False)
                        Grid.SetColumn(Bullet, 0)
                        Row.Children.Add(Bullet)
                        Dim Body = MakeText(Line.Substring(2).Trim(), 12, "ColorBrushGray2")
                        Body.LineHeight = 19
                        Grid.SetColumn(Body, 1)
                        Row.Children.Add(Body)
                        ListStack.Children.Add(Row)
                    Next
                    Panel.Children.Add(ListStack)
                Else
                    Dim Para = MakeText(String.Join(vbCrLf, Lines), 12, "ColorBrushGray2")
                    Para.LineHeight = 20
                    Para.Margin = New Thickness(0, TopMargin, 0, 0)
                    Panel.Children.Add(Para)
                End If
            Next
            Return Panel
        End Function

    End Module

End Namespace
