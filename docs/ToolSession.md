# 工具条逻辑抽离（方案 C）：ToolSession

本文是 `docs/AnnotationBar.md` §4 里方案 C 的详细计划。只做计划，不动代码。

## 0 结论

| 项 | 内容 |
| --- | --- |
| 做法 | 把「画笔预设 + 当前工具设置 + 自动回退计数 + 选区样式查询」收进一个与窗口无关的 `ToolSession`；两个窗口各持一份实例，只保留渲染函数 |
| XAML | 仍两份，接受重复；只加两个附加属性把「工具值」从 `Tag`、`MinWidth` 里拿出来 |
| 逻辑量 | 工具逻辑从 819 行降到约 340 行，两份复制的处理器变成转调 |
| 不做 | 不引入 MVVM 框架、不给画布套 VM、不动拖动/折叠/窗口区域/选区条定位 |
| 分步 | 四步，每步可编译可回退；主窗口先迁，批注栏后迁 |

## 1 实测事实

### 1.1 工具态的写入点

| 位置 | 次数 | 说明 |
| --- | --- | --- |
| `MainWindow.Tools.cs` | 12 | 荧光笔、颜色、粗细、模式、印章、清屏、曲线拟合 |
| `MainWindow.ToolAutoRevert.cs:103` | 1 | 回退到画笔 |
| `MainWindow.Commands.cs:69` | 1 | 删除/剪切前清印章 |
| `Annotation/AnnotationBar.Tools.cs` | 13 | 与主窗口逐行对应，多出的一处是高亮关断分支 |
| `Annotation/AnnotationBar.Revert.cs:103` | 1 | 同上 |
| `Annotation/AnnotationBar.Selection.cs:263` | 1 | 同上 |

合计 29 处直写 `DrawingAttributes`，没有单一写入口。

### 1.2 画笔预设的两份状态

| 字段 | 位置 | 谁写 |
| --- | --- | --- |
| `pen`（`DrawingAttributes`） | `MainWindow.Tools.cs:17`、`AnnotationBar.Tools.cs:17` | 颜色、粗细、荧光笔、曲线拟合、退出荧光笔时回填 |
| `Ink.DrawingAttributes`（`DrawingAttributesNext`） | 画布 DP | 上表 32 处 |

`pen` 是「用户选的那支笔」，DP 是「画布当前生效的工具」。两者各自写、各自读，判断当前处于什么工具时又去读控件（`colorRadio`、`thicknessRadio`）。

### 1.3 视图细节被当数据用

| 位置 | 现象 |
| --- | --- |
| `MainWindow.Tools.cs:183-191`、`AnnotationBar.Tools.cs` 同名方法 | `radio.Tag` 的图标码（`E73C`、`EA3A`、`ED60`、`ED61`、`EF20`）反查 `InkCanvasNextMode` |
| `MainWindow.Tools.cs:232` | `radio.MinWidth` 当粗细分档值 |
| `MainWindow.SelectionStyle.cs:66` | 选区第二行用 `radio.MinWidth` 与 `radio.Background` 反查 |
| `MainWindow.Tools.cs:93-97` | 勾选态从 `colorRadio`、`thicknessRadio` 字段写出；字段又由点击处理器写 |

### 1.4 画布 DP 的两条行为（决定迁移能否直接照抄）

- `CoerceDrawingAttributes`：值相等时返回**同一个实例**，不触发 `DrawingAttributesChanged`（`InkCanvasNext/DrawingAttributesNext.cs:128-133`）。重复写入与重复渲染都无事件代价。
- `Normalize`：`Mode` 不是 `Ink` 或 `Select` 时强制 `Stamp = None`（同文件 149-161）。写「橡皮 + 克隆」这类组合会被吞掉，迁移时不必自己防。

### 1.5 依赖工具态的其它部位

| 位置 | 依赖 |
| --- | --- |
| `MainWindow.Menu.cs:60` | 设置窗口关闭后回写 `FitToCurve` |
| `MainWindow.xaml.cs:82` | 构造期按设置写 `FitToCurve` |
| `MainWindow.ToolAutoRevert.cs` | 自动回退三开关取自设置；计数随 `OperationCompleted`、`SelectionChanged` 推进 |
| `InkCanvasNext.EraserLabel` | 自动回退的剩余次数显示 |
| `DebugVisual.Status.cs` | 只读画布 DP，不受影响 |

## 2 目标结构

```
ToolSession（无窗口）
├── 画笔预设 pen
├── 当前工具（只通过画布 DP 读写）
├── 自动回退计数
├── 选区样式的共同值查询
└── Changed 事件
        │
        ├── MainWindow：RenderTools( ) + 一行式处理器
        └── AnnotationBar：RenderTools( ) + 一行式处理器
```

### 2.1 `ToolSession` 的职责

| 职责 | 说明 |
| --- | --- |
| 拥有画笔预设 | `pen` 从窗口搬进来，构造参数给初值（主窗口 `#E6E6E6`，批注栏 `#FF4345`） |
| 写工具态 | 所有 `DirectionAttributes` 写入只在类内出现 |
| 自动回退 | 身份、计数、选区会话、`EraserLabel` |
| 选区样式查询 | `SelectedColor`、`SelectedThickness` 的共同值判断（现在的 `TryUniform`） |
| 通知 | 画布的三个事件在本类内吞掉，向上只发一个 `Changed` |
| 曲线拟合 | `FitToCurve` 属性，替代窗口上的同名属性 |

### 2.2 对外 API

```csharp
internal sealed class ToolSession
{
    public ToolSession(InkCanvasNext canvas, DrawingAttributes initialPen);

    public event EventHandler? Changed;

    public InkCanvasNextMode Mode { get; }
    public StampAction Stamp { get; }
    public bool IsHighlighter { get; }
    public Color Color { get; }
    public double Thickness { get; }
    public bool IsPen { get; }
    public Color? SelectedColor { get; }
    public double? SelectedThickness { get; }

    public bool FitToCurve { get; set; }

    public void SetColor(Color color);
    public void SetThickness(double thickness);
    public void SetHighlighter(bool on);
    public void SetMode(InkCanvasNextMode mode);
    public void SetStamp(StampAction stamp, bool on);
    public void Clear( );
    public void SetSelectedColor(Color color);
    public void SetSelectedThickness(double thickness);
}
```

行为约定（逐条对应现有实现，迁移时必须一致）：

| 方法 | 行为 |
| --- | --- |
| `SetColor` | 形状模式下点当前色 → 回画笔；否则只换笔色并保持形状模式；退出荧光笔时从 `pen` 起改；写 `pen` |
| `SetThickness` | 同上，改的是宽高 |
| `SetHighlighter` | 开：以当前 `pen` 派生高亮；关：回到 `pen`；两种都写 `Mode = Ink`、`Stamp = None` |
| `SetMode` | 传当前模式即回画笔（`Ink`），否则进该模式并复位到 `pen`、清印章 |
| `SetStamp` | 开：`Clone` 要求 `HasSelection`，`Paste` 要求剪贴板有墨迹，否则不动；关：当前印章相符才清 |
| `Clear` | 清印章、`ClearMultiTouchVisuals`、`Strokes.Clear` |
| `SetSelectedColor` / `SetSelectedThickness` | 转调画布，无其它写 |
| `FitToCurve` | 写 `pen`，同时把画布的拟合位改过来 |
| 自动回退 | `OperationCompleted` 与 `SelectionChanged` 由本类订阅；达到次数写 `Mode = Ink` + `pen`；`EraserLabel` 由本类写 |

`IsPen` 的定义沿用现有 `penHidden` 取反：非荧光笔、非工具模式（擦除/选择）、无印章。

### 2.3 工具值的附加属性

新增 `LightBoard/ToolValue.cs`，两个附加属性由 `[AttachedDependencyProperty]` 生成（与仓库其它依赖属性同一种写法），类型必须是 `public`，否则生成的 `public` 分部声明会与 `internal` 冲突：

| 属性 | 类型 | 用在哪 |
| --- | --- | --- |
| `ToolValue.Mode` | `InkCanvasNextMode` | 直线、圆、橡皮、按笔擦、选择 |
| `ToolValue.Thickness` | `double` | 粗细 5 档 |

同一个类型还放三样视图元数据：`ColorGroup`、`ThicknessGroup`、`SelectionColorGroup` 三个组名常量，以及 `Matches(radio, color)`、`Matches(radio, thickness)` 两个比对函数，两个窗口的渲染共用。

`Tag` 继续表示图标，不再承担数据。颜色仍取 `RadioButton.Background`（就是色值本身，不算反查）。

### 2.4 宿主的渲染函数

每个窗口一个 `RenderTools( )`，订阅 `Session.Changed` 后调用：

| 控件 | 写入 |
| --- | --- |
| `HighlighterToggle` | `IsHighlighter` |
| `CloneButton` / `PasteButton` | `Stamp` 比对 |
| 颜色组 | `IsPen && 背景色 == Color` |
| 粗细组 | `IsPen && MinWidth == Thickness` |
| 橡皮、按笔擦、选择、直线、圆 | `Mode` 比对 |
| 选区第二行 | `SelectedColor` / `SelectedThickness` 比对；`SelectionStyleRow` 的显隐仍由窗口管 |

颜色组与粗细组需要容器可枚举：给中栏第二行的 `StackPanel` 加 `x:Name="ToolRow"`（主窗口与批注栏各一处）。`colorRadio`、`thicknessRadio` 两个字段随渲染函数一起删除。

### 2.5 窗口剩下什么

| 保留 | 理由 |
| --- | --- |
| 一行式处理器（`Click` → `Session.SetX`） | 事件属于视图 |
| 主窗口在工具切换后追加 `ApplyCursorMode(false)`（批注栏 `LeavePassThrough`） | 穿透是窗口行为 |
| 选区条定位、快捷键、命令绑定 | 几何与路由 |
| 拖动、折叠、窗口区域、翻页栏 | 窗口行为 |

## 3 迁移映射

### 3.1 主窗口

| 现有 | 迁移后 |
| --- | --- |
| `pen`、`colorRadio`、`thicknessRadio` 字段 | 删；`pen` 进 `ToolSession` |
| `IsToolMode` / `IsShapeMode` | 进 `ToolSession`（private static） |
| `HighlighterBoxClicked` | `private void HighlighterBoxClicked(...) => tools.SetHighlighter(HighlighterToggle.IsChecked == true);` |
| `ColorRadioChecked` | `tools.SetColor(brush.Color)` |
| `ThicknessRadioClick` | `tools.SetThickness(ToolValue.GetThickness(radio))` |
| `ModeRadioChecked` | `tools.SetMode(ToolValue.GetMode(radio))` |
| `CloneClick` / `PasteClick` | `tools.SetStamp(StampAction.Clone / Paste, toggle.IsChecked == true)` |
| `EraseAll` | `tools.Clear( )` |
| `RefreshToolChecks` | 换成 `RenderTools( )`（读 session） |
| `FitToCurve` 属性 | 转调 `tools.FitToCurve`（`MainWindow.Menu.cs:60` 与构造期仍可用） |
| `MainWindow.ToolAutoRevert.cs` 整个文件 | 删；逻辑进 `ToolSession` |
| `CanvasNextDrawingAttributesChanged` | 删；`ToolSession` 自己订阅 |
| `CanvasOperationCompleted` | 删；`ToolSession` 自己订阅 |
| `CanvasNextSelectionChanged` 里的 `TrackSelectionSession`、`SyncSelectionStyle` | 前一个进 session，后一个由 `RenderTools` 承担；窗口只留选区条显隐 |
| `MainWindow.Toolbar.cs` 的选区条定位 | 不动 |

### 3.2 批注栏

与主窗口一一对应，差异只有一处：每个工具处理器先调 `LeavePassThrough( )` 再调 session。渲染函数同样读 session，颜色/粗细组换成批注栏自己的容器。

`AnnotationBar.Revert.cs` 整个文件删除。

## 4 分步实施

| 步 | 内容 | 验收 |
| --- | --- | --- |
| 1 | 加 `ToolValue` 附加属性；两份 XAML 补属性、补 `ToolRow` 名；处理器改为读 `ToolValue`（其余不动） | 编译；工具切换行为与现在完全一致 |
| 2 | 新增 `ToolSession`（暂不接线），把 `pen`、`IsToolMode`、`IsShapeMode`、自动回退、选区共同值判断搬进去 | 编译；无人引用 |
| 3 | 主窗口接线：字段与四个文件里的处理器改转调，删 `ToolAutoRevert.cs`，加 `RenderTools` | 手工逐个工具走一遍；`LightBoard.Tests` 的 Toolbar 集合全绿 |
| 4 | 批注栏接线，同一步的重演 | 手工走一遍批注栏；拖动、折叠、穿透不受影响 |

第 1 步与第 2 步都不改变行为，出问题时回退代价最低；第 3 步是唯一的大改，测试覆盖面最全，放在批注栏之前。

## 5 不变量（迁移后必须成立）

| 编号 | 条件 |
| --- | --- |
| I1 | `InkCanvasNext.DrawingAttributes` 只在 `ToolSession` 内写 |
| I2 | 画笔预设只存在于 `ToolSession` |
| I3 | 窗口处理器不读 `Tag`、不读 `MinWidth` |
| I4 | 勾选态只由 `RenderTools` 写，`RenderTools` 只由 `Session.Changed` 触发 |
| I5 | 自动回退的计数与 `EraserLabel` 只有 `ToolSession` 写 |
| I6 | 窗口之间的差异只剩：初始笔色、是否在工具切换时退出穿透、控件容器 |

## 6 收益与残留

| 项 | 现状 | 迁移后 |
| --- | --- | --- |
| 工具逻辑行数 | 819（两份） | 约 340（一份） |
| 直写 `DrawingAttributes` | 32 处 | 0 处（窗口内） |
| 视图细节反查 | `Tag` 图标码、`MinWidth` | 0 处 |
| 残留重复 | 两份 XAML、两份渲染、两份一行式处理器 | 两份 XAML、两份渲染、两份一行式处理器 |

渲染函数会重复，但它只读状态、只写控件，改错一眼能看出来；工具行为改错会静默生效，两者代价不同，这才是值得花的力气。

## 7 测试

自动（现有 `MainWindowHost` 可直接用）：

| 用例 | 断言 |
| --- | --- |
| `SetMode_SameTwice_ReturnsToPen` | 连点两次橡皮，`Mode == Ink` |
| `SetColor_WhileShapeMode_KeepsShape` | 直线模式下点另一个颜色，`Mode` 仍为 `Line` |
| `SetColor_SameColorWhileShape_ReturnsToPen` | 点当前色，`Mode == Ink` |
| `SetHighlighter_Off_RestoresPenColor` | 开再关，颜色回到预设 |
| `SetStamp_CloneWithoutSelection_KeepsStamp` | 无选区点克隆，印章不变 |
| `AutoRevert_AfterCount_ReturnsToPen` | 计数到设定值，`Mode == Ink` |
| `RenderTools_AfterExternalWrite_ChecksMatch` | 直接写画布 DP，勾选态与之一致 |

手工：颜色、粗细、荧光笔、橡皮、选择、直线、圆、粘贴、克隆、清屏各点一次；自动回退开启后擦两次；批注栏重复一遍，并确认点工具会退出穿透。

## 8 风险

| 编号 | 现象 | 原因 | 对策 |
| --- | --- | --- | --- |
| R1 | 迁移后勾选态残留 | 有写入点没走 session | 按 §1.1 的 32 处逐个核销 |
| R2 | 点当前颜色不回画笔 | `SetColor` 需要「当前色」概念，session 要区分「点的是当前笔色」与「点的是同色」 | 用 `ToolSession.Color` 与传入色比较，不看控件 |
| R3 | 批注栏点工具后鼠标不回来 | 渲染与穿透是两个写点 | 处理器顺序固定为「先 `LeavePassThrough`，再改工具」 |
| R4 | 组件测试找不到控件 | 渲染函数改成遍历容器 | `ToolRow` 命名后按组名过滤，逻辑树可达 |
| R5 | 自动回退吃掉别人的计数 | 两次迁移期各有一份订阅 | 第 3 步一次性删旧订阅，不留并存 |

## 9 待决策

| 编号 | 问题 | 选项 | 推荐 |
| --- | --- | --- | --- |
| D1 | 工具值用附加属性还是命令参数 | 附加属性 / 命令化 | 附加属性，改动面小 |
| D2 | `Tag` 是否改存数据、图标换别的 | 保留 `Tag` 存图标 / 换 `ContentTemplate` | 保留 |
| D3 | 颜色与粗细的勾选靠字段还是靠遍历 | 保留字段 / 遍历容器比对 | 遍历，字段随之删除 |
| D4 | 自动回退这次一起迁 | 一起 / 以后 | 一起，避免两份计数并存 |
| D5 | `RenderTools` 触发粒度 | 每次 `Changed` 全量写 / 只写变化的控件 | 全量写，控件写入无事件代价 |
| D6 | 先迁主窗口还是批注栏 | 主窗口先 / 批注栏先 | 主窗口先，测试兜得住 |

## 10 影响面

| 文件 | 改动 |
| --- | --- |
| `LightBoard/ToolValue.cs` | 新增，37 行，附加属性由生成器产出 |
| `LightBoard/ToolSession.cs` | 新增，293 行 |
| `LightBoard/MainWindow.Tools.cs` | 266 → 126 行，选区第二行的三个处理器并入 |
| `LightBoard/MainWindow.ToolAutoRevert.cs` | 删除 |
| `LightBoard/MainWindow.Commands.cs` | 预览执行里清印章改走 session |
| `LightBoard/MainWindow.xaml.cs` | 构造期初始化 session，删画布事件订阅 |
| `LightBoard/MainWindow.Menu.cs` | `FitToCurve` 转调 session |
| `LightBoard/MainWindow.SelectionStyle.cs` | 删除，内容并入 `MainWindow.Tools.cs` |
| `LightBoard/MainWindow.xaml` | 加 `ToolRow`、`ToolValue.*` |
| `LightBoard/Annotation/AnnotationBar.Tools.cs` | 310 → 约 130 行 |
| `LightBoard/Annotation/AnnotationBar.Revert.cs` | 删除 |
| `LightBoard/Annotation/AnnotationBar.Selection.cs` | 回退清印章改走 session；选区第二行的处理器并入 `AnnotationBar.Tools.cs`，这里只留定位与命令 |
| `LightBoard/Annotation/AnnotationBar.xaml` | 加 `ToolRow`、`ToolValue.*` |
| `README.md`、`CHANGELOG.md` | 无用户可见变化，不写 |

## 11 实施后修正

方案 C 已落地。以下为实施中与计划的差异。

| 项 | 计划 | 实际 |
| --- | --- | --- |
| 文件拆分 | 一个 `ToolSession.cs` | 两个：`ToolSession.cs`（工具与查询，293 行）与 `ToolSession.Revert.cs`（自动回退，143 行），单个文件不超 384 行 |
| 逻辑行数 | 819 → 约 340 | 单份 436 行；两窗口的视图接线 101 + 39 + 137，总量约 713（原含选区样式同步约 944）。净减约 230 行，真正的收益是行为单点与 29 处直写归零 |
| 勾选字段 | 删除 `colorRadio`、`thicknessRadio` | 已删；渲染按 `ToolRow`/`ThicknessRow`/`BarRow`/`BarBody` 遍历分组比对 |
| 选区样式同步 | `SyncSelectionStyle` 随渲染函数走 | 已并入 `RenderTools` 的 `RenderSelectionStyle`，两窗口各一份；`TryUniform` 进 `ToolSession.Uniform` |
| 印章前提不满足 | 未细化 | `SetStamp` 在不动工具的分支显式发 `Changed`，让宿主把开关弹回未勾选（原来靠 `RefreshToolChecks`） |
| 清印章入口 | 未列 | 新增 `ToolSession.ClearStamp`，供两窗口的 `PreviewExecuted` 调用 |
| 批注栏穿透 | 处理器先退出穿透再改工具 | 颜色、粗细、模式总是先退出；荧光笔、克隆、粘贴只在打开时退出，关掉时不打扰穿透 |
| 测试 | 计划新增 7 条自动用例 | 未新增；只把两个既有测试文件里的 `host.Window.X` 改为 `host.Window.Tools.X`（29 处），用例本身未改 |
| 附加属性写法 | 手写 `RegisterAttached` | 改用 `[AttachedDependencyProperty]`，类型改为 `public`；组名与比对函数一起放进同类 |
| 文件行数 | 39 ~ 293 不等 | 合并 `MainWindow.SelectionStyle.cs` 与批注栏的三个选区处理器后，本次涉及的 9 个文件落在 37 ~ 293 行 |
| `ToolbarAssertions` | 未提 | 未改，仍按 `radio.MinWidth` 读档位；XAML 的 `MinWidth` 与 `ToolValue.Thickness` 取同一组值 |

### 11.1 已确认的计划假设

| 假设 | 验证 |
| --- | --- |
| 值相等时写画布 DP 不触发事件 | 成立，`CoerceDrawingAttributes` 返回同实例，重复渲染无代价 |
| `Mode` 非 Ink/Select 时印章被强制清空 | 成立，`SetMode` 不必自己防 |
| 勾选态可以由状态反推，不必记「上一次点的控件」 | 成立，`IsPen` + 颜色/粗细比对覆盖了全部档位 |
| 自动回退可以只在会话里订阅一次 | 成立，两窗口不再各挂一份 `OperationCompleted` |

### 11.2 未覆盖

| 项 | 原因 |
| --- | --- |
| 批注栏的工具点击与穿透联动 | 需要真实句柄与窗口形状 |
| 颜色、粗细在 150% 缩放下的渲染 | 需要目标机 |
| 粘贴与克隆的剪贴板前提 | 需要真实剪贴板内容 |
