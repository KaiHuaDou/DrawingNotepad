# 工具栏工具态

范围：主工具栏全部工具控件、选区工具条、`Esc` / `Delete` / `Ctrl+X` / 翻页入口与自动回退。左工具栏、右工具栏、背景单选不改变工具态，见 §8。工具条与批注栏共用 `ToolSession` 与 `ToolValue`，行为与视图层分离。

## 1. 工具状态

工具态只有一个值 `DrawingAttributesNext`，由画布保存：

| 字段 | 取值 | 初值 |
| --- | --- | --- |
| `Mode` | `Ink`、`Shape`、`EraseArea`、`EraseStroke`、`Select`、`Laser` | `Ink` |
| `ShapeKind` | `Line`、`Arrow`、`Rectangle`、`Circle` | `Line` |
| `Stamp` | `None`、`Clone`、`Paste` | `None` |
| `DrawingAttributes` | 颜色、宽高、笔尖、`FitToCurve`、`IgnorePressure`、`IsHighlighter` | `#E6E6E6`、3、椭圆、曲线拟合开 |

画布只暴露可读写依赖属性 `DrawingAttributes`；所有写入直接赋值 `DrawingAttributes = DrawingAttributes with { ... }`。切模式并清印章要显式写这两个字段。`DrawingAttributes` 子项在写入与读取时都克隆。依赖属性的 Coerce 归一化非法组合：

| 条件 | 结果 |
| --- | --- |
| `Mode`、`ShapeKind` 或 `Stamp` 枚举值未定义 | 分别取 `Ink`、`Line`、`None` |
| `Mode ∉ { Ink, Select }` | `Stamp = None` |

宿主保存普通笔预设 `pen`（`ToolSession.pen`）与初始笔触属性。颜色候选值来自 `ColorPalette`，由 `ColorBar` 生成色块，粗细由滑动条提供，宿主不保存单选控件。高亮预设由 `pen` 派生：

```csharp
private static DrawingAttributes CreateHighlighter(DrawingAttributes source)
{
    var attributes = source.Clone( );
    attributes.Color = Colors.Yellow;
    attributes.Width = attributes.Height = 36;
    attributes.StylusTip = StylusTip.Ellipse;
    attributes.IgnorePressure = true;
    attributes.IsHighlighter = true;
    return attributes;
}
```

激光预设由 `pen` 派生：固定 `LaserColor`，宽高沿用 `pen`，`IsHighlighter = false`、`IgnorePressure = true`、`FitToCurve = false`；半透明由 `LaserPen` 的图层透明度实现。

## 2. 不变式

| ID | 条件 |
| --- | --- |
| I1 | `Stamp ≠ None` ⇒ `Mode ∈ { Ink, Select }` |
| I2 | 静止且非只读时，每次写 `DrawingAttributes` 之后画布编辑模式按 `DrawingAttributes.Mode` 映射（`Ink` / `EraseStroke` 取原生模式，其余取 `None`；盖章时一律 `None`），内层笔触属性等于 `DrawingAttributes.DrawingAttributes`；手势进行中编辑模式在迁出 `Idle` 时应用 |
| I3 | 勾选态与 `DrawingAttributes` 一致，满足 §6 的公式 |
| I4 | 前置条件不成立的点击不改 `DrawingAttributes`，由 `ToolSession.Changed` 让宿主写回勾选 |

高亮与模式互不约束：`IsHighlighter` 只是笔触属性，切高亮由 A4 同时写 `Mode = Ink`。激光笔与荧光笔同属锁定预设：激光固定红色（半透明由 `LaserPen` 图层透明度实现），颜色与粗细点击会退出预设并改写普通画笔。

## 3. 状态图

```mermaid
stateDiagram-v2
    direction LR
    state "Ink" as Ink
    state "工具：EraseArea / EraseStroke / Select" as Tool
    state "形状：Shape + ShapeKind" as Shape
    state "激光：Laser" as Laser

    [*] --> Ink
    Ink --> Tool: A3
    Ink --> Shape: A3
    Ink --> Laser: A14
    Tool --> Ink: A3 再点当前项 / A1 A2 / A4 / A5
    Shape --> Ink: A3 再点当前项 / A1 A2 点当前颜色或粗细 / A4 / A5
    Tool --> Tool: A3 换另一种工具
    Tool --> Shape: A3
    Tool --> Laser: A14
    Shape --> Tool: A3
    Shape --> Shape: A3 换另一种形状 / A1 A2 换色或换宽
    Shape --> Laser: A14
    Laser --> Ink: A14 / A1 A2 / A4 / A5 / A6
    Laser --> Tool: A3
    Laser --> Shape: A3
    Ink --> Ink: A4
```

`A4` 两个方向都把 `DrawingAttributes` 写为高亮预设或 `pen`，同时把 `Mode` 写为 `Ink`，开关值取自 `HighlighterToggle.IsChecked`。

自动回退（`ToolSession.Revert`）是状态图之外的回到画笔的路径：橡皮、荧光笔、选择按会话计数，达到设定次数后写入 `Mode = Ink`、`Stamp = None`、`DrawingAttributes = pen`，与 `A4` 取消同款。计数与清零见 `ToolSession.Revert.cs`：工具身份（高亮、`Mode`、印章）变化清零；选择在清空选区时记一次。

形状不参与上述计数：成功提交一笔即写入 `Mode = Ink` 并保留 `ShapeKind`，不受“自动回退”开关影响。双击形状按钮固定的本次激活不回退，切到其他工具后恢复默认。

## 4. 动作

| ID | 触发 | 前置 | 状态写入 |
| --- | --- | --- | --- |
| A1 | 颜色色块 `Click` | `ColorBar` 色块的 `Background` 是 `SolidColorBrush`，否则不处理 | 按 §5；`ColorBar.Selection = true` 时操作选区颜色 |
| A2 | 粗细单选 `Click` | 发送者是 `RadioButton`，否则不处理 | 按 §5 |
| A3 | 模式单选 `Click` | 发送者是 `RadioButton` | 工具按钮：`DrawingAttributes = DrawingAttributes with { Mode = prev == X ? Ink : X, Stamp = None, DrawingAttributes = pen }`；形状按钮见 §7 |
| A4 | 荧光笔 `ToggleButton` `Click` | — | 勾选：`DrawingAttributes = DrawingAttributes with { DrawingAttributes = CreateHighlighter(pen), Mode = Ink, Stamp = None }`；取消：`DrawingAttributes = DrawingAttributes with { DrawingAttributes = pen, Mode = Ink, Stamp = None }` |
| A5 | 粘贴 `ToggleButton` `Click` | 勾选时剪贴板含 `InkSerializedFormat` | 勾选且前置成立：`DrawingAttributes = DrawingAttributes with { DrawingAttributes = pen, Stamp = Paste, Mode = Ink }`；勾选但前置不成立：不改状态，`Changed` 让宿主写回勾选；取消勾选且 `Stamp = Paste`：`DrawingAttributes = DrawingAttributes with { Stamp = None }` |
| A6 | 克隆 `ToggleButton` `Click` | 勾选时 `HasSelection` | 勾选且前置成立：`DrawingAttributes = DrawingAttributes with { DrawingAttributes = pen, Stamp = Clone, Mode = Ink }`；勾选但前置不成立：不改状态，`Changed` 让宿主写回勾选；取消勾选且 `Stamp = Clone`：`DrawingAttributes = DrawingAttributes with { Stamp = None }` |
| A7 | 清屏 `Click` | — | `Stamp = None`，收回在途多指预览，清空激光轨迹，随后清空当前页墨迹 |
| A14 | 激光笔 `ToggleButton` `Click` | — | 勾选：`DrawingAttributes = DrawingAttributes with { Mode = Laser, Stamp = None, DrawingAttributes = CreateLaser(pen) }`；取消：`DrawingAttributes = DrawingAttributes with { Mode = Ink, Stamp = None, DrawingAttributes = pen }` |

A3 的 `X` 由控件的 `ToolValue.Mode` 附加属性给出；形状按钮只设 `ToolValue.ShapeKind`：

| 控件 | `Mode` | `ShapeKind` |
| --- | --- | --- |
| 线段 | — | `Segment` |
| 射线 | — | `Ray` |
| 直线 | — | `Line` |
| 箭头 | — | `Arrow` |
| 矩形 | — | `Rectangle` |
| 圆 | — | `Circle` |
| 橡皮 | `EraseArea` | — |
| 笔迹擦除（`Collapsed`，无可见入口） | `EraseStroke` | — |
| 选择 | `Select` | — |

更多形状按钮为占位，`IsEnabled = false`，点击不改工具态。激光笔是 `ToggleButton`（A14），不参与 A3 的单选矩阵。

形状按钮双击进入保持态：本次激活不自动回退；普通点选在成功提交一笔后回到画笔。

形状按钮排由 `LightBoard/Tools/ShapeToolBar.xaml` 提供，主窗口与批注栏共用；帮助面板与测试通过 `RadioOf` 取按钮。

## 5. 颜色与粗细的效果

颜色与粗细经 `ToolSession.SetColor` / `SetThickness` 写 `pen` 与 `DrawingAttributes`；`ColorBar` 色块的 `Background` 与 `ToolValue.Thickness` 只作取值来源，勾选由 `ColorBar` 与宿主按 §6 写回。

| 当前 | `Mode` | `Stamp` | 笔触属性 |
| --- | --- | --- | --- |
| 形状模式 ∧ 点击项等于 `pen` 的颜色或粗细 | `Ink` | `None` | `pen` |
| 形状模式 ∧ 点击项不同 | 不变 | `None` | `pen` 换色或换宽 |
| 擦除、选择 | `Ink` | `None` | `pen` 换色或换宽 |
| 印章激活 | `Ink` | `None` | `pen` 换色或换宽 |
| 激光 | `Ink` | `None` | `pen` 换色或换宽 |
| 画笔、荧光笔 | 不变 | `None` | `pen` 换色或换宽 |

高亮期间点颜色或粗细时，以 `pen` 为基准改写，不带上高亮的黄色、36 DIP 与忽略压感。激光期间同理：固定红色预设被放弃，写回普通画笔。

勾选只在 `ToolSession.Changed` 时刷新；外部直接改内层 `DrawingAttributes` 实例不会触发刷新，下一次工具写入会覆盖。需要调整画笔时写外层 `DrawingAttributes`。

## 6. 勾选态

`IsToolMode(Mode)` ⇔ `Mode ∈ { EraseArea, EraseStroke, Select, Laser }`。

| 控件 | 勾选 ⇔ |
| --- | --- |
| 颜色、粗细 | `¬DrawingAttributes.IsHighlighter ∧ ¬IsToolMode(Mode) ∧ Stamp = None` |
| 线段 | `Mode = Shape ∧ ShapeKind = Segment` |
| 射线 | `Mode = Shape ∧ ShapeKind = Ray` |
| 直线 | `Mode = Shape ∧ ShapeKind = Line` |
| 箭头 | `Mode = Shape ∧ ShapeKind = Arrow` |
| 矩形 | `Mode = Shape ∧ ShapeKind = Rectangle` |
| 圆 | `Mode = Shape ∧ ShapeKind = Circle` |
| 面积擦除 | `Mode = EraseArea` |
| 笔迹擦除 | `Mode = EraseStroke` |
| 选择 | `Mode = Select` |
| 荧光笔 | `DrawingAttributes.IsHighlighter` |
| 激光笔 | `Mode = Laser` |
| 克隆 | `Stamp = Clone` |
| 粘贴 | `Stamp = Paste` |

形状按钮未固定时用浅蓝底，双击固定后用与其他工具一致的选中色。更多形状不参与勾选。

批注栏在穿透状态下工具控件全部不勾，选区颜色与粗细按选中笔画的共同值勾选，混色或没有对应档位时全不勾。

`CanvasDrawingAttributesChanged` 依次调用 `TrackIdentity`、`UpdateRevertLabel`、`Changed`；宿主在 `RenderTools` 里按上表写回勾选。控件只监听 `Click`，程序写 `IsChecked` 不会再次进入处理程序。

## 7. 模式点击矩阵（A3）

行为当前模式，列为点击的模式，单元格为写入后的状态。`Shape(X)` 表示 `Mode = Shape` 且 `ShapeKind = X`。每格同时清掉印章并把笔触属性写回 `pen`；非形状模式下 `ShapeKind` 保留，不参与写入。

| 当前 ＼ 点击 | 线段 | 箭头 | 矩形 | 圆 | 面积擦除 | 笔迹擦除 | 选择 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Ink` | `Shape(Segment)` | `Shape(Arrow)` | `Shape(Rectangle)` | `Shape(Circle)` | `EraseArea` | `EraseStroke` | `Select` |
| `Shape(Segment)` | `Ink` | `Shape(Arrow)` | `Shape(Rectangle)` | `Shape(Circle)` | `EraseArea` | `EraseStroke` | `Select` |
| `Shape(Arrow)` | `Shape(Segment)` | `Ink` | `Shape(Rectangle)` | `Shape(Circle)` | `EraseArea` | `EraseStroke` | `Select` |
| `Shape(Rectangle)` | `Shape(Segment)` | `Shape(Arrow)` | `Ink` | `Shape(Circle)` | `EraseArea` | `EraseStroke` | `Select` |
| `Shape(Circle)` | `Shape(Segment)` | `Shape(Arrow)` | `Shape(Rectangle)` | `Ink` | `EraseArea` | `EraseStroke` | `Select` |
| `EraseArea` | `Shape(Segment)` | `Shape(Arrow)` | `Shape(Rectangle)` | `Shape(Circle)` | `Ink` | `EraseStroke` | `Select` |
| `EraseStroke` | `Shape(Segment)` | `Shape(Arrow)` | `Shape(Rectangle)` | `Shape(Circle)` | `EraseArea` | `Ink` | `Select` |
| `Select` | `Shape(Segment)` | `Shape(Arrow)` | `Shape(Rectangle)` | `Shape(Circle)` | `EraseArea` | `EraseStroke` | `Ink` |

激光笔不在本矩阵：A14 在 `Laser` 与 `Ink` 之间切换；激光期间点颜色或粗细退出到 `Ink` 并改写 `pen`（§5）。

## 8. 清理与命令入口

| ID | 入口 | 结果 |
| --- | --- | --- |
| N1 | `DrawingAttributes` 的 Coerce | 非法组合按 §1 表改回合法值；同值写入返回当前值，不触发事件 |
| A8 | `Esc` | 窗口 `InputBindings` 把 `Cancel` 命令送到画布；`CancelExecuted` 有选区时先清空选区，再 `ResetTouchState`，最后 `Stamp = None`。批注栏的 `Esc` 不经过命令，由窗口关闭批注栏 |
| A9 | `Delete`、`Ctrl+X` | 命令可执行（有选区且非只读）时，窗口在 `PreviewExecuted` 中先 `ClearStamp`，再执行画布命令 |
| A10 | 翻页 | `Strokes` 替换触发 `ApplyStrokes`：清空选区、`Stamp = None`、清空激光轨迹、复位触点与历史 |
| A11 | 主窗口失活 | 只重置触点；激光轨迹按时间继续消失 |
| A12 | 自动回退 | 橡皮、荧光笔、选择达到设定次数后写入 `Mode = Ink`、`Stamp = None`、`DrawingAttributes = pen`；形状成功提交一笔即回画笔，双击固定的本次激活除外，见 §3 |
| A13 | 选区变换 | 旋转 90°、水平/垂直翻转、方向键微调与 `Ctrl+D` 只改选区笔画，不读写 `DrawingAttributes` |

不改变 `DrawingAttributes` 的控件：

| 区域 | 控件 |
| --- | --- |
| 左工具栏 | 关闭、最小化、文件菜单、背景、切换窗口 |
| 右工具栏 | 收起与展开、菜单、上一页、页码、下一页 |
| 主工具栏 | 展开开关（只改高度）、撤销、重做、更多形状（`IsEnabled = false`） |
| 选区工具条 | 复制、旋转、翻转、方向键与复制副本 |
| 背景弹窗 | 底色单选：网格、纯白、纯黑 |
| 更多菜单 | 屏幕批注、放映批注、视频展台（可勾选）；计时、抽选、帮助、设置、关于、调试与文件菜单项 |
| 批注栏 | 手柄、穿透开关、展开开关（只改高度）、退出、撤销、重做 |

选区工具条按动作分派：复制不改变工具态，剪切与删除按 A9，克隆按 A6。

## 9. 规则与代码对照

| 规则 | 代码 |
| --- | --- |
| `DrawingAttributesNext`、`DrawingAttributes` 依赖属性、`CoerceDrawingAttributes`、`Normalize` | `LightBoard/InkCanvasNext/DrawingAttributesNext.cs` |
| 内层笔触属性的观察 | `LightBoard/InkCanvasNext/TaperInkCanvas.cs`：`ObserveDefaultDrawingAttributes` |
| 状态机的工具快照 | `LightBoard/InkCanvasNext/States.cs`：`Snapshot` |
| A1 | `LightBoard/Tools/ColorBar.xaml.cs`：`ColorClick`；行为在 `LightBoard/Tools/ToolSession.cs`：`SetColor`、`SetSelectedColor` |
| A2 | 同上：`ThicknessRadioClick`；行为在 `ToolSession.SetThickness` |
| A3、工具值映射 | 工具按钮：`ModeRadioChecked`；值取 `LightBoard/Tools/ToolValue.cs` 的 `Mode` 附加属性；行为在 `LightBoard/Tools/ToolSession.cs`：`SetMode`。形状按钮在 `LightBoard/Tools/ShapeToolBar.xaml.cs`：`ShapeRadioClick`，写 `Shape` 或 `PinShape` |
| A4 | `LightBoard/Tools/MainWindow.Tools.cs`：`HighlighterBoxClicked`；行为在 `ToolSession.SetHighlighter`、`CreateHighlighter` |
| A5 | 同上：`PasteClick`；行为在 `ToolSession.SetStamp` |
| A6 | 同上：`CloneClick`；行为同上 |
| A14 | `LightBoard/Tools/MainWindow.Tools.cs`：`LaserPenClick`；行为在 `LightBoard/Tools/ToolSession.cs`：`Laser` 属性 |
| 激光轨迹 | `LightBoard/InkCanvasNext/LaserPen.cs`、`LaserStroke.cs` |
| A7 | 同上：`EraseAll`；行为在 `ToolSession.Clear` |
| A8 | `LightBoard/InkCanvasNext/Commands.cs`：`CancelExecuted`；窗口绑定在 `LightBoard/MainWindow.Commands.cs`；批注栏的 `Esc` 在 `AnnotationBar.xaml.cs`：`WindowPreviewKeyDown` |
| A9 | `LightBoard/MainWindow.Commands.cs`：`MainWindowPreviewExecuted`；批注栏在 `AnnotationBar.Selection.cs`：`BarPreviewExecuted` |
| A10 | `LightBoard/InkCanvasNext/InkCanvasNext.xaml.cs`：`ApplyStrokes`；翻页在 `LightBoard/MainWindow.Pages.cs` |
| A11 | `LightBoard/MainWindow.xaml.cs`：`WindowDeactivated` |
| A12 | `LightBoard/Tools/ToolSession.Revert.cs`：`CountToolOperation`、`Revert`、`TrackSelection`；计数入口 `ToolSession.CanvasOperationCompleted`，形状一次回退与保持在同一入口 |
| A13 | `LightBoard/InkCanvasNext/Commands/Commands.Selection.cs`；工具栏按钮绑定见 `MainWindow.Commands.cs` |
| 勾选刷新 | `LightBoard/Tools/ToolSession.cs`：`Changed`；`LightBoard/Tools/MainWindow.Tools.cs`：`RenderTools`；`LightBoard/Tools/AnnotationBar.Tools.cs`：`RenderTools` |

## 10. 核对顺序

1. §1 的字段、初值与 `Normalize` 表逐项对照 `DrawingAttributesNext.cs`
2. §2 的不变式逐条对照 `DrawingAttributes` 的 Coerce 与 §4 的写入
3. §6 的勾选公式逐行对照两个 `RenderTools`
4. §7 的矩阵逐格对照 A3 的 `DrawingAttributes = DrawingAttributes with { Mode = prev == X ? Ink : X, Stamp = None, DrawingAttributes = pen }`
5. §8 的入口逐行对照调用点
6. 跑控制测试与宿主测试，重点看失败前置、翻页、`Esc` 与自动回退
