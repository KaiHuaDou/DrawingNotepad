# 批注栏（AnnotationBar）改造方案

本文只给方案，不动代码。基线为 2026-12-03 的工作区状态：`Annotation/` 文件夹收纳屏幕批注与放映批注，`AnnotationBar` 已从 `OverlayWindow` 改名，光标模式用 `SetWindowRgn` 把窗口缩成批注栏。

## 0 摘要

| 项 | 结论 |
| --- | --- |
| 首选路线 | 方案 A：把主窗口 `CenterBorder` 的两行与 `SelectionBorder` 的两行连同处理器整块复制到 `AnnotationBar`，接受重复 |
| 重复量 | 约 890 行（XAML 216 行 + C# 约 674 行），改造后 `AnnotationBar` 约 1150 行，必须拆成 4 个 partial 文件 |
| 关键风险 | 两份工具条各自演化；`SyncToolState`、自动回退、选区定位这套宿主逻辑要么复制要么裁掉 |
| 更省的路线 | 方案 C（共享 `ControlTemplate` + 命令化）删除约 800 行重复，代价是主窗口一并迁移 |
| 待决策 | D1 ~ D9，见 §6，全部给了默认选项 |

## 1 需求

| 编号 | 需求 | 解读与默认做法 |
| --- | --- | --- |
| R1 | 批注栏全面照抄主窗口 `CenterBorder` | 复刻两行结构与控件集合：第一行粗细 5 档、直线、圆、粘贴；第二行展开开关、选择、颜色 8 个、荧光笔、橡皮、撤销、重做、清屏。栏高 55、展开时高度翻倍、`ContainerStyle` 外框、`toolbarScale` 缩放一并照抄 |
| R2 | 翻页只在 PPT 模式显示，位置在右下角 | 翻页组从栏内拆出，改为独立的右下角小栏：上一页、页码、下一页；`AnnotationBarMode.Screen` 时整块 `Collapsed` |
| R3 | 去掉笔按钮，鼠标穿透只由穿透开关控制 | 删除 `PenRadio`；其余按钮只改笔与工具状态，不再顺带关闭穿透；穿透开关是 `cursorMode` 的唯一写点 |
| R4 | 新增一个按钮：拖动栏；单击把栏收缩成一个按钮 | 手柄按钮：按下并移动超过 4 DIP 进入拖动，未移动的单击折叠整栏，折叠后只剩该按钮，再单击展开 |
| R5 | 关闭按钮放在栏末尾 | `ExitButton` 作为栏内最后一个子项；第一行展开时仍在第二行末尾 |
| R6 | 加上选择功能 | `SelectRadio` + 完整选区工具条（复制、剪切、删除、克隆、顺/逆时针旋转、水平/垂直翻转、第二行颜色与粗细）+ 跟随定位 + 快捷键 |
| R7 | 折叠与穿透时窗口形状跟着变 | 窗口区域取「栏矩形 ∪ 翻页栏矩形」，折叠后只有手柄矩形；`LayoutUpdated` 刷新 |
| R8 | 机械重复优先 | 先按复制实现，允许两份代码并存；其它路线单列，供后续选择 |

两点必须写清的边界：

1. 屏幕批注的墨迹仍只存在批注栏画布，不进入板（当前行为，本文不改）。
2. 批注栏没有 `Popup`、没有页面列表、没有视频展台、没有自动备份，因此复制时这几类依赖可以整块丢掉。

## 2 现状基线

### 2.1 `AnnotationBar` 现状

`Annotation/AnnotationBar.xaml` 124 行，`Annotation/AnnotationBar.xaml.cs` 331 行。

| 项 | 现状 |
| --- | --- |
| 窗口 | `WindowStyle=None`、`Topmost`、`ShowInTaskbar=False`、`WindowChrome` 玻璃；`SourceInitialized` 里 `SetLayered` 与 `LayoutUpdated` 订阅 |
| 模式 | `AnnotationBarMode.Screen` / `SlideShow`，构造参数决定标题、翻页组显隐、`ShowActivated` |
| 定位 | `Follow( )` 钉住放映窗口；`Fill(reference)` 取参考窗口所在显示器（`MonitorFromWindow` + `GetMonitorInfo`） |
| 栏 | 单个底部居中的 `Border x:Name="Bar"`，`Margin="0,0,0,20"`、`ContainerStyle`、`Panel.ZIndex=64` |
| 栏内控件 | 笔、荧光笔、橡皮、粗细 5 档、颜色 8 个、撤销、重做、清屏、翻页组（`Pager`）、光标开关、关闭 |
| 画布 | `<ink:InkCanvasNext x:Name="Ink" Background="Transparent" />`，走无参构造，选项为默认值，与设置项无关 |
| 穿透 | `cursorMode` 为真时 `UpdateWindowRegion( )` 把窗口缩成 `Bar` 矩形；为假时 `ClearWindowRegion` |
| 事件 | `PrevRequested`、`NextRequested`、`ExitRequested` |
| 命令 | 只绑了撤销、重做与三条 `InputBindings` |

### 2.2 主窗口 `CenterBorder` 控件表

块范围 `MainWindow.xaml:185-312`。外框 `Height="55"`、`Margin="0,0,0,5"`、`ContainerStyle`、内部 `Grid` 两列（`241*` / `155*`）两行（`1*` / `Auto`）。

第一行（`Grid.ColumnSpan=2`，`Margin="0,0,0,10"`，`MainWindow.xaml:203-247`）：

| 行 | 控件 | 类型与样式 | 处理器 / 绑定 | 写入 |
| --- | --- | --- | --- | --- |
| 206 | 占位 | `Border Width=48 Hidden` | — | — |
| 207 | 粗细 1 | `RadioButton` + `SelectiveRadioStyle`，`MinWidth=1` | `ThicknessRadioClick` | `pen`、`DrawingAttributes` |
| 210 | 粗细 2 | 同上，`MinWidth=2` | 同上 | 同上 |
| 213 | 粗细 3 | 同上，`MinWidth=3`，`x:Name=DefaultThicknessRadio`，`IsChecked` | 同上 | 同上 |
| 218 | 粗细 5 | 同上，`MinWidth=5` | 同上 | 同上 |
| 221 | 粗细 10 | 同上，`MinWidth=10` | 同上 | 同上 |
| 224 | 占位 | `Border Width=39 Hidden` | — | — |
| 225 | 直线 | `RadioButton` + `RadioStyle`，`Tag=E73C`，`GroupName=EditGroup` | `ModeRadioChecked` | `Mode` |
| 228 | 虚线 | 同上，`IsEnabled=False` | 同上 | 占位 |
| 232 | 箭头线 | 同上，`IsEnabled=False` | 同上 | 占位 |
| 236 | 矩形 | 同上，`IsEnabled=False` | 同上 | 占位 |
| 240 | 圆 | 同上，`Tag=EA3A` | 同上 | `Mode` |
| 243 | 占位 | `Border Width=106 Hidden` | — | — |
| 244 | 粘贴 | `ToggleButton` + `LabelledToggleStyle`，`Content=" 粘贴"`，`Tag=E77F` | `PasteClick` | `Stamp` |

第二行（`Grid.Row=1`，`MainWindow.xaml:248-310`）：

| 行 | 控件 | 类型与样式 | 处理器 / 绑定 | 写入 |
| --- | --- | --- | --- | --- |
| 251 | 展开开关 | `ToggleButton` + `ChevronToggleStyle` | `MoreToggleClick` → `ApplyMoreToggle` | 栏高动画、`Tag` 图标 |
| 254 | 选择 | `RadioButton` + `RadioStyle`，`Tag=EF20` | `ModeRadioChecked` | `Mode=Select` |
| 257 | 占位 | `Border Width=24 Hidden` | — | — |
| 258 ~ 283 | 颜色 8 个 | `RadioButton` + `ColorRadioStyle`，`#1E1E1E`、`#E6E6E6`（`DefaultColorRadio`）、`#FF4345`、`#F99739`、`#ECD201`、`#9184EE`、`#2E7AE6`、`#4EC9B0` | `ColorRadioChecked` | `pen`、`DrawingAttributes` |
| 286 | 占位 | `Border Width=24 Hidden` | — | — |
| 287 | 荧光笔 | `ToggleButton` + `ToggleStyle`，`Tag=E7E6` | `HighlighterBoxClicked` | `DrawingAttributes` |
| 290 | 激光笔 | 同上，`IsEnabled=False` | — | 占位 |
| 294 | 占位 | `Border Width=24 Hidden` | — | — |
| 295 | 橡皮 | `RadioButton`，`Content=" 橡皮"`，`Tag=ED60` | `ModeRadioChecked` | `Mode=EraseArea` |
| 299 | 按笔擦 | `RadioButton`，`Visibility=Collapsed`，`Tag=ED61` | `ModeRadioChecked` | `Mode=EraseStroke` |
| 303 | 占位 | `Border Width=24 Hidden` | — | — |
| 304 | 撤销 | `Button` + `ButtonStyle`，`Tag=E7A7` | `BindCommand(InkCanvasNextCommands.Undo)` | 画布历史 |
| 305 | 重做 | 同上，`Tag=E7A6` | 同上 | 同上 |
| 306 | 清屏 | 同上，`Foreground=ChromeDangerBrush`，`Tag=E894` | `EraseAll` | `Strokes.Clear` |

### 2.3 主窗口 `SelectionBorder` 控件表

块范围 `MainWindow.xaml:511-598`，`Visibility=Collapsed`，`Style=ContainerStyle`，`RenderTransform` 由代码注入的 `selectionBorderOffset` 提供。

| 行 | 控件 | 类型 | 处理器 / 绑定 | 写入 |
| --- | --- | --- | --- | --- |
| 518 | 复制 | `Button`，`Tag=E8C8` | `Copy` | 剪贴板 |
| 519 | 剪切 | 同上，`Tag=E8C6` | `Cut` | 同上 |
| 520 | 删除 | 同上，`Tag=E74D` | `Delete` | 墨迹 |
| 521 | 克隆 | `ToggleButton` + `LabelledToggleStyle`，`Content=" 克隆"`，`Tag=F413` | `CloneClick` | `Stamp` |
| 524 | 占位 | `Border Width=32` | — | — |
| 525 | 顺时针 | `Button`，`Tag=E7AD`，`ToolTip` | `RotateClockwise` | 选区 |
| 528 | 逆时针 | 同上，`RenderTransform` 镜像 | `RotateCounterClockwise` | 选区 |
| 535 | 水平翻转 | 同上，`Tag=E8AB` | `FlipHorizontal` | 选区 |
| 538 | 垂直翻转 | 同上，`Tag=E8AB`，`RenderTransform` 旋转 | `FlipVertical` | 选区 |
| 545 | 占位 | `Border Width=32` | — | — |
| 546 | 第二行开关 | `ToggleButton` + `ChevronToggleStyle` | `SelectionStyleToggleClick` | `SelectionStyleRow` 显隐、重测尺寸 |
| 550 | 第二行 | `StackPanel`，`Visibility=Collapsed` | — | — |
| 554 ~ 577 | 颜色 8 个 | `RadioButton` + `ColorRadioStyle`，`GroupName=SelectionColorGroup` | `SelectionColorClick` | `SetSelectedColor` |
| 581 ~ 593 | 粗细 5 档 | `RadioButton` + `SelectiveRadioStyle`，`GroupName=SelectionThicknessGroup` | `SelectionThicknessClick` | `SetSelectedThickness` |

### 2.4 处理器与状态量

| 方法 | 位置 | 依赖 | 批注栏是否要 |
| --- | --- | --- | --- |
| `IsToolMode` / `IsShapeMode` | `MainWindow.Tools.cs:19-31` | 无 | 要 |
| `HighlighterBoxClicked` / `CreateHighlighter` | `MainWindow.Tools.cs:33-53` | `pen` | 要 |
| `FitToCurve` 属性 | `MainWindow.Tools.cs:55-74` | `pen`、设置 | 要 |
| `CanvasNextDrawingAttributesChanged` | `MainWindow.Tools.cs:76-81` | 自动回退 | 可选 |
| `RefreshToolChecks` | `MainWindow.Tools.cs:83-100` | 十个控件字段 | 要（按栏内控件改） |
| `CloneClick` | `MainWindow.Tools.cs:102-124` | `CloneButton`、`HasSelection` | 要 |
| `ColorRadioChecked` | `MainWindow.Tools.cs:126-161` | `pen`、`colorRadio` | 要 |
| `EraseAll` | `MainWindow.Tools.cs:163-169` | 画布 | 要 |
| `ModeRadioChecked` | `MainWindow.Tools.cs:171-199` | `pen`、`Tag` 图标 | 要 |
| `PasteClick` | `MainWindow.Tools.cs:201-228` | 剪贴板 | 要 |
| `ThicknessRadioClick` | `MainWindow.Tools.cs:230-265` | `pen`、`thicknessRadio` | 要 |
| `SelectionStyleToggleClick` / `SelectionColorClick` / `SelectionThicknessClick` / `SyncSelectionStyle` / `TryUniform` | `MainWindow.SelectionStyle.cs:16-84` | 选区 | 要 |
| `MeasureSelectionBorder` / `UpdateSelectionBorderPosition` | `MainWindow.Toolbar.cs:17-103` | `selectionBorderSize`、`selectionBorderOffset` | 要 |
| `ApplyToolbarScale` | `MainWindow.Toolbar.cs:107-125` | 设置 | 要 |
| `ApplyMoreToggle` | `MainWindow.Toolbar.cs:184-203` | 栏高 | 要（改名后复用） |
| `InitializeCommands` / `AddKeyBinding` / `BindCommand` | `MainWindow.Commands.cs:11-62` | 画布 | 要 |
| `MainWindowPreviewExecuted` | `MainWindow.Commands.cs:65-71` | `Stamp` 清零 | 要 |
| `CollapseExpandClick` | `MainWindow.Toolbar.cs:127-182` | 三块栏联动 | 否 |
| 自动回退全套 | `MainWindow.ToolAutoRevert.cs:1-121` | 设置、橡皮圈标签 | 建议要（决定见 D9） |

状态字段：`pen`（`DrawingAttributesNext`）、`colorRadio`、`thicknessRadio`、`selectionBorderSize`、`selectionBorderOffset`、`selectionBorderX/Y`、`selectionBorderUpdating`、`toolbarScale`。批注栏现有的 `pen` 字段与主窗口同名，复制时需要改名或合并。

事件接线（`MainWindow.xaml.cs`）：

| 行 | 接线 | 批注栏对应 |
| --- | --- | --- |
| 61 | `SelectionChanged` → `CanvasNextSelectionChanged` | 要 |
| 62 | `StrokesChanged` → `CanvasNextStrokesChanged` | 要（清空选区条） |
| 64 | `OperationCompleted` → `CanvasOperationCompleted` | 只在要自动回退时 |
| 65 | `DrawingAttributesChanged` → `CanvasNextDrawingAttributesChanged` | 要（刷新勾选） |
| 100 | `ViewOrSelectionChanged` → `UpdateSelectionBorderPosition` | 要 |

### 2.5 画布公开面（复制时会用到）

| 成员 | 位置 | 用途 |
| --- | --- | --- |
| `Mode`（`InkCanvasNextMode`：`Ink`、`EraseStroke`、`EraseArea`、`Select`、`Line`、`Circle`） | `InkCanvasNext/Modes.cs` | 工具切换 |
| `Stamp`（`StampAction`：`None`、`Clone`、`Paste`） | 同上 | 克隆、粘贴 |
| `SelectedCount` / `SelectedStrokes` / `HasSelection` | `InkCanvasNext/Strokes.cs:22,27,32` | 选区判断与样式同步 |
| `SetSelectedColor` / `SetSelectedThickness` | `InkCanvasNext/Strokes.cs:100,109` | 选区第二行 |
| `GetSelectionScreenBounds(Visual)` / `GetCanvasViewportBounds(UIElement)` | `InkCanvasNext/InkCanvasNext.xaml.cs:156,179` | 选区条跟随定位，任意 `Visual` 都能作为参照 |
| `SelectionToolbarGap`（8） | `InkCanvasNext/InkCanvasNext.Properties.cs:64` | 选区条间距 |
| `InkCanvasNextCommands` 21 条 | `InkCanvasNext/Commands.cs`、`Commands.Selection.cs` | 按钮与快捷键 |
| `ResetTouchState` / `ClearMultiTouchVisuals` | `InkCanvasNext/Devices.cs:19`、`MultiTouch.cs:127` | 清屏、模式切换 |

### 2.6 设置项

| 项 | 默认 | 用途 |
| --- | --- | --- |
| `EffectiveToolbarScale` | 1（0.75 ~ 1.5） | 三块栏与选区条的 `LayoutTransform` |
| `EffectiveFitToCurve` | true | 笔触拟合 |
| `EffectiveToolAutoRevert` / `Count` / `ShowRevertCount` | false / 1 / — | 工具自动回退 |
| `EffectiveSelectionDragMode` | 见设置 | 批注栏画布要跟随就必须改走 `CreateCanvasOptions` |
| `CreateCanvasOptions( )` | `Settings/Settings.cs:49` | 画布选项入口 |

### 2.7 现有测试的依赖

| 测试 | 影响 |
| --- | --- |
| `MainWindowHost` 及其派生用例 | 扫逻辑树找控件，方案 A 不动主窗口，全部照旧 |
| `BackgroundSwitchTests`、`ChromePaletteTests` | 只关心主窗口底色与配色，不受影响 |
| 批注栏没有任何测试宿主 | 方案 A 新增的处理器没有测试覆盖，只能手测 |

## 3 方案 A：机械重复

### 3.1 目标样子

```
┌ 手柄 ┬ 穿透 ┬ 展开 ┬ 选择 ┬ 颜色×8 ┬ 荧光笔 ┬ 橡皮 ┬ 撤销 ┬ 重做 ┬ 清屏 ┬ 关闭 ┐   ← 第二行，栏底部
├ 粗细×5 ┬ 直线 ┬ 圆 ┬ 粘贴 ─────────────────────────────────────────────────┤   ← 第一行，展开时出现
```

- 外框：底部居中起，可被拖到任意位置；`Height=55`，展开时动画到 110
- 折叠：除手柄外全部 `Collapsed`，外框缩成 28 × 28 左右
- 翻页（仅放映模式）：右下角独立小栏，与主栏同一样式，`Margin="0,0,20,20"`
- 选区工具条：与主窗口同结构，跟随选区；穿透开启时隐藏

### 3.2 XAML 复制清单

| 源 | 目标 | 行数 | 需要改动 |
| --- | --- | --- | --- |
| `MainWindow.xaml:185-312` 外框与两行 | `AnnotationBar.xaml` 的 `Bar` 内部 | 128 | 外框定位改为绝对定位 + `TranslateTransform`；`d:Height` 删除；`x:Name` 全部保留原名（两份文件互不冲突） |
| `MainWindow.xaml:206,224,243,257,286,294,303` 占位 `Border` | 同上 | 7 | 第一行的 48 / 39 / 106 占位可删（栏更窄时无意义），三个 24 保留 |
| `MainWindow.xaml:511-598` 选区条 | `AnnotationBar.xaml` 根 `Grid` 内，`Panel.ZIndex=4` | 88 | `RenderTransform` 留空，代码注入；`Visibility=Collapsed` 保留 |
| 现有 `Bar` 内的笔、粗细、颜色、撤销、重做、清屏、关闭 | 与复制块合并 | — | 删除旧块，避免同一批控件出现两次 |

新增的三块：

| 新增 | 结构 | 说明 |
| --- | --- | --- |
| 手柄按钮 | `Button x:Name="HandleButton"` + `ButtonStyle`，`Tag=E76F`，`ToolTip="拖动，单击收起"` | 第二行第一个子项；`PreviewMouseLeftButtonDown`、`MouseMove`、`MouseLeftButtonUp` |
| 穿透开关 | `ToggleButton x:Name="PassThroughToggle"` + `ToggleStyle`，`Tag=E8B0`，`IsChecked=True` | 原 `CursorToggle` 改名；`Click` 只调 `ApplyCursorMode` |
| 翻页小栏 | 独立 `Border x:Name="Pager"` + `ContainerStyle`，右下角，内含上一页、`PageText`、下一页 | 从 `Bar` 内移出；`Screen` 模式 `Collapsed` |

### 3.3 C# 复制清单

建议拆成四个文件，单文件控制在 384 行以内：

| 文件 | 内容 | 约行数 |
| --- | --- | --- |
| `Annotation/AnnotationBar.xaml.cs` | 窗口生命周期、模式、定位、事件、画布尺寸 | 200 |
| `Annotation/AnnotationBar.Tools.cs` | 复制 `MainWindow.Tools.cs` 的中栏部分：`pen`、`colorRadio`、`thicknessRadio`、`RefreshToolChecks`、`ModeRadioChecked`、`ColorRadioChecked`、`ThicknessRadioClick`、`HighlighterClick`、`PasteClick`、`CloneClick`、`EraseAll`、`IsToolMode`、`IsShapeMode`、`FitToCurve` | 260 |
| `Annotation/AnnotationBar.Selection.cs` | 复制 `MainWindow.SelectionStyle.cs` 与 `MainWindow.Toolbar.cs:17-103`：选区条定位、样式同步、选区事件、命令绑定 | 240 |
| `Annotation/AnnotationBar.Bar.cs` | 展开动画、拖动、折叠、窗口区域、`LayoutUpdated` 刷新 | 180 |

逐方法复制对照：

| 源方法 | 复制后 | 改动 |
| --- | --- | --- |
| `MainWindow.Tools.cs:19-31` | 原样 | 无 |
| `MainWindow.Tools.cs:33-53` | `HighlighterClick` / `CreateHighlighter` | `ApplyPen` 不再改穿透，只写属性 |
| `MainWindow.Tools.cs:55-74` | `FitToCurve` | 无 |
| `MainWindow.Tools.cs:76-81` | 可选 | 只在要自动回退时 |
| `MainWindow.Tools.cs:83-100` | 原样 | 控件字段少两个（无激光笔、无按笔擦） |
| `MainWindow.Tools.cs:102-124` | 原样 | 无 |
| `MainWindow.Tools.cs:126-161` | 原样 | `colorRadio` 初值改为 `DefaultColorRadio` |
| `MainWindow.Tools.cs:163-169` | 原样 | 无 |
| `MainWindow.Tools.cs:171-199` | 原样 | `Tag` 映射保留；没有 `ED61` 分支也能删掉 |
| `MainWindow.Tools.cs:201-228` | 原样 | 无 |
| `MainWindow.Tools.cs:230-265` | 原样 | `thicknessRadio` 初值改为 `DefaultThicknessRadio` |
| `MainWindow.SelectionStyle.cs:16-84` | 原样 | 无 |
| `MainWindow.Toolbar.cs:17-33` | 原样 | 无 |
| `MainWindow.Toolbar.cs:38-103` | 原样 | 无；`SelectionBorder.Parent` 在批注栏是根 `Grid` |
| `MainWindow.Toolbar.cs:107-125` | 简化 | 只作用于 `Bar`、`SelectionBorder`、`Pager` |
| `MainWindow.Toolbar.cs:184-203` | `ApplyExpand` | 高度动画对 `Bar` 生效 |
| `MainWindow.Commands.cs:11-71` | 原样 | 目标画布换成 `Ink`；快捷键补全 |
| `MainWindow.ToolAutoRevert.cs` 全套 | 原样 | 见 D9 |

### 3.4 新增行为

**拖动与折叠（R4）**

- `Bar` 从 `HorizontalAlignment=Center, VerticalAlignment=Bottom` 改为 `HorizontalAlignment=Left, VerticalAlignment=Top` 加 `TranslateTransform`；初始位置在 `Loaded` 后按窗口尺寸算成底部居中
- 手柄按下：记录 `Bar` 当前平移与鼠标位置，`CaptureMouse`
- 移动超过 4 DIP：进入拖动，逐帧写 `TranslateTransform`，夹紧到窗口内（留栏宽与栏高）
- 抬起时位移小于 4 DIP：视为单击，切换折叠
- 折叠：除手柄外的子项全部 `Collapsed`，`Bar` 的 `Padding` 保持，外框自然收缩；同时刷新窗口区域
- 展开：按折叠前的状态恢复（展开行、选区条显隐、穿透开关）
- 拖动中不刷新窗口区域，抬起后补一次；`LayoutUpdated` 也会补

**穿透开关（R3）**

- `ApplyCursorMode(bool)` 拆成两件事：窗口区域写入、开关勾选
- 删除 `PenRadio` 与 `ApplyPen` 里的 `ApplyCursorMode(false)`
- 工具切换（颜色、粗细、荧光笔、橡皮、选择、清屏、粘贴、克隆）只写 `DrawingAttributes`
- 穿透开启时工具按钮仍可点（栏内可点），只是画布不可见、不可写

**翻页右下（R2）**

- `Pager` 从 `Bar` 移出，右下 `Margin="0,0,20,20"`
- 窗口区域计算加上 `Pager`（可见时）
- `Pager` 显隐由模式决定，`Screen` 模式不进区域计算

**选区（R6）**

- `SelectRadio` 加入 `EditGroup`，`Tag=EF20`
- 选区条与主窗口同结构，第二行默认收起
- 接线：`SelectionChanged`、`StrokesChanged`、`ViewOrSelectionChanged`、`DrawingAttributesChanged`
- 快捷键：撤销、重做、删除、复制、剪切、粘贴、全选、取消、旋转与翻转、微调、复制副本
- 穿透开启时选区条 `Collapsed`（窗口只在栏区存在，看得见点不到，留着会误导）

### 3.5 状态量

| 量 | 类型 | 说明 |
| --- | --- | --- |
| `pen` | `DrawingAttributesNext` | 画笔预设，初值 `CreateDefault( )` 并把颜色改成 `#FF4345` |
| `colorRadio` / `thicknessRadio` | `RadioButton?` | 当前笔对应的单选，初值取 `DefaultColorRadio` / `DefaultThicknessRadio` |
| `selectionBorderSize` | `Size?` | 选区条测量缓存 |
| `selectionBorderOffset` | `TranslateTransform` | 选区条位置 |
| `selectionBorderX/Y` | `double` | 抖动抑制 |
| `barOffset` | `TranslateTransform` | 栏位置 |
| `collapsed` / `dragging` | `bool` | 折叠与拖动状态 |
| `pager` | `bool` | 反映射模式，现有字段沿用 |

### 3.6 影响面

| 文件 | 改动 |
| --- | --- |
| `Annotation/AnnotationBar.xaml` | 重写，124 → 约 450 行 |
| `Annotation/AnnotationBar.xaml.cs` | 拆四个 partial，合计约 880 行 |
| `Annotation/AnnotationBar.Mode.cs`（可选） | 放 `AnnotationBarMode` 与折叠状态机 |
| `Annotation/ScreenAnnotation.cs` / `PresentationAnnotation.cs` | 不需要改（事件签名不变） |
| `MainWindow.*` | 不动 |
| `docs/`、`README.md`、`CHANGELOG.md` | 见 §9 |

### 3.7 重复量

| 单元 | 行数 |
| --- | --- |
| 中栏 XAML | 128 |
| 选区条 XAML | 88 |
| `Tools.cs` 复制部分 | 247 |
| `SelectionStyle.cs` | 85 |
| `Toolbar.cs` 复制部分 | 150 |
| `Commands.cs` 复制部分 | 62 |
| `ToolAutoRevert.cs` | 121 |
| 合计 | 约 881 |

两份代码的分叉点预计出现在：颜色表、粗细档位、`Tag` 图标、浮点阈值、命令清单。每次改工具条要改两处，且编译器不会提醒。

### 3.8 收敛手段（不改结构的前提下）

| 手段 | 做法 |
| --- | --- |
| 常量集中 | 颜色表、粗细档位、图标码、`SelectionToolbarGap` 抽到 `Annotation/ToolbarConstants.cs`（两处都引用），XAML 里仍各写一遍 |
| 测试护栏 | 给 `AnnotationBar` 加轻量宿主，断言「栏内控件名集合」与主窗口一致的若干关键项，防止漏改 |
| 注释互指 | 两个文件的文件头互相指明另一份的位置，改一处时能看到另一处 |

## 4 其它路线

### 4.1 方案 B：抽 `UserControl`

`ToolPalette.xaml` 一份 XAML + partial class，宿主传入画布与设置。

| 项 | 内容 |
| --- | --- |
| 结构 | `UserControl` 内含中栏两行与展开动画；宿主用 `<local:ToolPalette Canvas="{Binding}"/>` 放置 |
| 状态 | `pen`、`colorRadio`、`thicknessRadio`、自动回退计数搬进控件；`SelectionBorder` 仍留宿主（要按画布视口定位） |
| 主窗口改动 | `MainWindow.Tools.cs` 整体删除，`MainWindow.xaml` 中栏换成控件；`ToolAutoRevert` 迁入；测试 `MainWindowHost` 的控件查找沿逻辑树仍能找到控件 |
| 收益 | 一份实现，两处渲染；改一次两处生效 |
| 代价 | 需要你确认新增 `UserControl`（仓库约定）；一次迁移约 500 行，回归面覆盖全部工具条行为；控件与宿主的边界要定清楚（谁持有画布、谁管快捷键） |
| 风险 | 中栏与 `CollapseExpandClick` 的三栏联动、`EdgeHintGap`、视频展台让位都在主窗口侧，拆控件后要重新接线 |

### 4.2 方案 C：共享模板 + 命令化（无 UserControl）

把中栏做成 `ResourceDictionary` 里的 `ControlTemplate`，按钮全部改成 `Command` + `CommandParameter`，命令实现在一个静态类里按「当前画布」执行。

| 项 | 内容 |
| --- | --- |
| 结构 | `Theme.xaml` 增 `ToolPaletteStyle`（`Border` 模板）与 `ToolButtonStyle`；两个窗口各放一个 `Border` 引用同一模板 |
| 逻辑 | 新增 `ToolCommands.cs`：每个按钮一条 `RoutedCommand` 或一个 `ICommand`，`CommandTarget` 指向画布；勾选态由宿主订阅 `DrawingAttributesChanged` 刷新 |
| 收益 | 删除约 800 行重复；模板一份，样式一致；主窗口一并受益 |
| 代价 | 每个按钮要引入参数与命令，勾选反映（`RadioButton.IsChecked`）仍要逐项写；XAML 里 `Click=` 全部移除；约 400 行新代码 |
| 风险 | `ControlTemplate` 里的事件与命名查找更难懂；`RadioButton` 的 `Command` 与 `Click` 触发次序要实测；工具态同步逻辑从「散在处理器里」变成「一个刷新函数」，需要一次完整回归 |

### 4.3 方案 D：共享状态类，XAML 两份

`ToolState`（`pen`、`colorRadio`、`thicknessRadio`、自动回退计数）单份，两个窗口各持有实例，XAML 与处理器仍两份。

| 项 | 内容 |
| --- | --- |
| 收益 | 状态逻辑单份，分叉风险减半 |
| 代价 | 约 300 行新代码，重复量只降到 600 行左右 |
| 结论 | 收益不够，只作为 A 与 B 之间的过渡 |

### 4.4 方案 E：工具条实例跨窗口租借

进入批注时把 `CenterBorder` 与 `SelectionBorder` 从主窗口逻辑树摘下，挂到批注栏窗口。

| 项 | 内容 |
| --- | --- |
| 收益 | 零重复，一份实例 |
| 代价 | 换父级要处理 `Popup`（属于原窗口）、动画基线、`LayoutTransform`、测量缓存、事件绑定；主窗口在批注期间隐藏但仍持有其余三块栏，逻辑树跨越两个窗口，`TransformToAncestor` 与 `FindResource` 行为都要重验 |
| 结论 | 风险远大于收益，否决 |

### 4.5 方案 F：撤销拆窗

屏幕批注回到主窗口（单窗口模式，用窗口形状只留一根栏），批注栏只服务放映。

| 项 | 内容 |
| --- | --- |
| 收益 | 复用主窗口全部实现，零重复 |
| 代价 | 与上一轮需求相反；屏幕批注的墨迹会进入当前页，桌面透出依赖窗口形状 |
| 结论 | 只在「屏幕批注必须写进板」时才考虑 |

### 4.6 方案 G：构建期生成

用源生成器或 T4 从一份声明生成两份 XAML/C#。

| 项 | 内容 |
| --- | --- |
| 收益 | 结构唯一 |
| 代价 | 构建链复杂、调试困难、仓库里没有先例 |
| 结论 | 否决 |

## 5 对比

| 维度 | A 机械重复 | B UserControl | C 模板 + 命令 | D 共享状态 | E 租借实例 | F 回到单窗口 |
| --- | --- | --- | --- | --- | --- | --- |
| 重复行数（改造后） | 约 880 | 约 40 | 约 120 | 约 600 | 0 | 0 |
| 单一改动点 | 否 | 是 | 是 | 部分 | 是 | 是 |
| 需要你确认 `UserControl` | 否 | 是 | 否 | 否 | 否 | 否 |
| 主窗口改动 | 无 | 中 | 中 | 小 | 大 | 大 |
| 一次实施的工作量 | 中（复制为主） | 大 | 大 | 中 | 大 | 大 |
| 回归面 | 仅批注栏 | 主窗口 + 批注栏 | 主窗口 + 批注栏 | 主窗口 + 批注栏 | 两窗口全部 | 全部 |
| 失败回滚成本 | 低（新文件为主） | 中 | 中 | 低 | 高 | 高 |
| 适合当前阶段 | 是 | 之后 | 之后 | 过渡 | 否 | 否 |

结论：先用 A 把功能跑通；等工具条稳定（颜色表、档位、命令清单定稿）再走 B 或 C 合并。先 A 后 B 的迁移路径清晰：A 的两份文件正好是 B 的控件实现原型。

## 6 待决策

| 编号 | 问题 | 选项 | 推荐 |
| --- | --- | --- | --- |
| D1 | 折叠后翻页小栏是否保留 | 保留 / 一并隐藏 | 一并隐藏，折叠即「让出屏幕」 |
| D2 | 栏位置是否跨会话记忆 | 不记 / 存到设置 | 不记，批注栏是临时窗口 |
| D3 | 折叠后的手柄外观 | 原样 / 换图标 / 加文字 | 原样加 `ToolTip`，不换图标 |
| D4 | 收起与展开是否需要动画 | 无 / 100 ~ 150 ms | 无动画，区域刷新即时 |
| D5 | 工具按钮是否顺带关闭穿透 | 关闭 / 不关闭 | 不关闭，按 R3 只由开关控制 |
| D6 | 穿透开启时是否隐藏选区条 | 隐藏 / 保留 | 隐藏 |
| D7 | 批注栏画布是否跟随设置项 | 跟随 / 保持默认 | 跟随，构造改走 `CreateCanvasOptions( )` |
| D8 | 批注栏是否需要自动回退 | 要 / 不要 | 要，与主窗口一致 |
| D9 | 主窗口是否本轮一起迁移 | 不动 / 同步 | 不动，等 B/C 时一起 |
| D10 | 第一行的三个占位 `Border` | 照抄 / 删掉 | 删掉，栏内间距按实际需要写 |

## 7 实施顺序（方案 A）

| 步 | 内容 | 验收 |
| --- | --- | --- |
| 1 | `AnnotationBar.xaml` 换成两行结构：手柄、穿透开关、展开开关、选择、颜色、荧光笔、橡皮、撤销、重做、清屏、关闭；翻页移到右下 | 编译通过；手工看栏外观与主窗口一致 |
| 2 | `AnnotationBar.Tools.cs` 复制工具态处理器与 `RefreshToolChecks`；命令绑定补齐 | 颜色、粗细、荧光笔、橡皮、清屏、粘贴、克隆逐个可用 |
| 3 | `AnnotationBar.Selection.cs`：`SelectRadio`、选区条、定位、样式同步、命令与快捷键 | 框选、移动、缩放、旋转、翻转、复制、剪切、删除可用；选区条跟随 |
| 4 | `AnnotationBar.Bar.cs`：拖动、折叠、展开动画、窗口区域（栏 ∪ 翻页 ∪ 手柄） | 拖动后穿透范围跟随；折叠只剩手柄；再点展开 |
| 5 | 画布选项与工具栏倍率接设置 | 改倍率后栏与选区条一起缩放；改拟合后新笔画生效 |
| 6 | 文档与 `CHANGELOG.md` 最后一节 | 与实现一致 |

每步单独可跑，第 4 步是唯一的窗口行为改动，风险集中在那里。

## 8 测试

自动（需要新建宿主，构造 `AnnotationBar` 不 `Show`）：

| 用例 | 断言 |
| --- | --- |
| `ModeRadioClick_Select_SetsSelectMode` | 点选择后 `DrawingAttributes.Mode == Select` |
| `ToolClick_DoesNotChangePassThrough` | 点颜色、粗细、荧光笔、橡皮后 `PassThroughToggle.IsChecked` 不变 |
| `PassThroughToggle_DoesNotChangeTool` | 拨开关后 `DrawingAttributes` 不变 |
| `Collapse_HidesEveryChildExceptHandle` | 折叠后栏内除手柄外的子项全为 `Collapsed` |
| `Collapse_Twice_RestoresRow` | 连点两次后 `Bar.Height` 与展开行回到折叠前 |
| `ScreenMode_HidesPager` | `Screen` 模式下翻页栏 `Collapsed` |
| `SelectionChanged_ShowsSelectionBar` | 有选区时选区条 `Visible`，清空后 `Collapsed` |

手工（目标机、带笔与触屏）：

1. 进入屏幕批注：只见批注栏，桌面完全可见
2. 拨穿透开关关闭：栏外区域可写；开关打开：鼠标与笔一起落到桌面
3. 拖动手柄：栏跟手，松手后穿透范围仍只覆盖栏
4. 单击手柄：栏缩成一个按钮；再点展开，状态与折叠前一致
5. 展开第一行：粗细、直线、圆、粘贴可用
6. 选择：框选、移动、缩放、旋转、翻转、复制、剪切、删除、第二行改颜色与粗细
7. 放映批注：翻页在右下角，点上一页下一页翻片，键 `PageDown` 仍有效
8. 折叠状态下放映翻页：翻页栏一并隐藏
9. 150% 缩放与副屏各重复 2、3、7
10. 关闭批注栏：主窗口回来，菜单勾选清空

不可自动测：窗口区域（离屏窗口没有句柄）、拖动、多显示器定位。降级为手工清单。

## 9 文档

| 文件 | 改动 |
| --- | --- |
| `README.md` 界面段 | 补批注栏的控件、折叠与拖动、翻页位置 |
| `docs/Toolbar.md` §8 | 批注栏不改变工具态的入口表 |
| `CHANGELOG.md` 最后一节 | 三条：批注栏工具条、折叠加拖动、翻页右下 |
| `docs/AnnotationBar.md`（本文） | 实施后补「实施后修正」 |

## 10 风险

| 编号 | 现象 | 原因 | 对策 |
| --- | --- | --- | --- |
| R1 | 两份工具条行为分叉 | 复制后各自演化 | 常量集中 + 关键项测试护栏 + 文件头互指 |
| R2 | 拖动中窗口区域不跟随 | 区域只在 `LayoutUpdated` 与抬笔时刷新 | 拖动结束补刷一次；拖动中不刷 |
| R3 | 折叠后无法点开 | 区域只剩手柄，但手柄被 `Bar` 的 `Padding` 挤到可视区外 | 折叠时按手柄矩形单独算区域，不受 `Padding` 影响 |
| R4 | 选区条在穿透开启时乱飘 | 视口坐标与窗口区域不一致 | 穿透开启时直接 `Collapsed` |
| R5 | 展开动画与区域刷新争抢 | 动画改高度，`LayoutUpdated` 每帧重设区域 | 采用 D4 的「无动画」即可规避 |
| R6 | 批注栏文件超出 384 行 | 复制量集中 | 按 §3.3 拆四个 partial 文件 |
| R7 | 主窗口与批注栏同名控件导致 `x:Name` 冲突 | 不同 XAML 文件的命名域相互独立 | 无需处理，但代码里两边字段同名，靠 partial 类隔离 |

## 附录 A 当前 `AnnotationBar` 与目标差异

| 项 | 现在 | 目标 |
| --- | --- | --- |
| 栏结构 | 单行 | 两行，第一行可展开 |
| 笔按钮 | 有 `PenRadio` | 删除 |
| 穿透 | 光标开关，且工具按钮顺带关闭 | 只由穿透开关控制 |
| 翻页 | 栏内中间 | 右下角独立小栏，仅放映模式 |
| 位置 | 固定底部居中 | 可拖动，初始底部居中 |
| 折叠 | 无 | 手柄单击折叠成一个按钮 |
| 关闭 | 栏末尾 | 栏末尾（不变） |
| 选择 | 无 | 完整选区与选区工具条 |
| 撤销/重做 | 有 | 有，并补快捷键 |
| 画布选项 | 默认 | 跟随设置 |

## 11 实施后修正

方案 A 已落地。以下为实施中与计划的差异与新发现的事实。

| 项 | 计划 | 实际 |
| --- | --- | --- |
| 决策 | D1 ~ D10 待定 | D1 保留翻页；D2 位置记忆、D4 动画本轮不做；D5 工具按钮关闭穿透；D10 占位 `Border` 照抄 |
| 文件拆分 | 4 个 partial | 5 个：主文件、`Tools`、`Selection`、`Bar`、`Revert`（自动回退单独成文件，避免 `Tools` 逼近 384 行） |
| 合计行数 | 约 1150 | C# 1142 行、XAML 279 行，合计 1421 行 |
| 栏内层级 | 手柄与两行并列 | 手柄在第二行 `StackPanel` 内，第一行包成 `BarRow`，第二行其余子项包成 `BarBody`；折叠即隐藏这两个容器并把 `Bar.Height` 置为 `NaN` |
| 手柄事件 | 按下、移动、抬起 | 全部走隧道路由（`PreviewMouseLeftButtonDown/Up/Move`）。`ButtonBase` 的 `Click` 在拖动后仍会触发，因此折叠判定放在抬起事件里，`Click` 不接 |
| 清区域时机 | `UpdateWindowRegion` 内按状态分派 | 未穿透时直接返回；`SetWindowRgn(null)` 只在 `ApplyCursorMode(false)` 里执行，避免 `LayoutUpdated` 每帧重设区域 |
| 画布构造 | 沿用 XAML 声明 | 改由代码构造并以 `CreateCanvasOptions( )` 传入设置；尺寸从 0 起，由 `Ink.SizeChanged` 写入 `CanvasSize` |
| 栏位置 | 首次定位后由拖动决定 | 增加 `barMoved`：未拖动过时每次窗口尺寸变化都重新落到底部居中，`Fill` / `Follow` 改变窗口尺寸后位置仍正确 |
| 默认笔色 | `#FF4345` | 保持红色，并把该色放到颜色组第二位作为 `DefaultColorRadio`；主窗口的默认色是 `#E6E6E6` |
| 激光笔占位 | 未提 | 照抄主窗口的禁用 `LaserPenToggle`，保持栏宽与控件顺序一致 |
| 工具栏倍率 | 未细化 | `Bar`、`Pager`、`SelectionBorder` 三个 `LayoutTransform`；位置与区域换算乘倍率 |
| 测试 | 计划新增 7 条自动用例 | 未新增，本轮由用户自行验证 |

### 11.1 已确认的计划假设

| 假设 | 验证 |
| --- | --- |
| 中栏第一行在栏高 55 时被布局裁掉，只露出一行 | 成立，`Grid` 的 `1*` 行给子项加布局裁剪，复制后行为一致 |
| 选区条定位可作用于批注栏 | 成立，`GetSelectionScreenBounds` / `GetCanvasViewportBounds` 接受任意 `Visual` |
| 窗口区域取栏与翻页栏并集即可覆盖折叠态 | 成立，折叠后 `Bar` 的矩形自然缩到手柄，无需单独分支 |
| 画布换成代码构造不影响墨迹坐标 | 成立，`Normalize` 与 `CanvasSize` 写入后视图为 1:1 且偏移 0 |

### 11.2 未覆盖

| 项 | 原因 |
| --- | --- |
| 拖动、折叠、窗口区域 | 需要真实句柄与鼠标，离屏窗口测不了 |
| 150% 缩放下栏与选区条位置 | 需要目标机实测 |
| 放映批注的翻页与写盘 | 需要 PowerPoint 实机 |
| 屏幕批注退出后主窗口恢复 | 需要实机确认焦点与窗口状态 |
