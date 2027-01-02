# `InkCanvasNext` 类

基于 WPF `InkPresenter` 显示干墨的墨迹画布控件，提供墨迹书写、擦除、选择、形状绘制、激光笔、撤销与重做、多指书写、手写笔输入及边缘滚动提示。

命名空间：`InkCanvasNext`  
程序集：`LightBoard`

**继承层次结构**  
`Object` → `DispatcherObject` → `DependencyObject` → `Visual` → `UIElement` → `FrameworkElement` → `Control` → `ContentControl` → `UserControl` → `InkCanvasNext`

## 语法

```csharp
public partial class InkCanvasNext : UserControl
```

控件可在代码中创建，也可在 XAML 中声明；XAML 使用无参数构造函数，并以 `CanvasSize`、`OffsetX`、`OffsetY` 覆盖默认值。视觉树与图层在 `InkCanvasNext.xaml` 中声明，不依赖宿主资源。

## 构造函数

### `InkCanvasNext()`

初始化 `InkCanvasNext` 类的新实例，供 XAML 或设计器创建。画布尺寸与初始视图取主屏派生默认值，可在 XAML 中用属性覆盖。

```csharp
public InkCanvasNext( );
```

### `InkCanvasNext(Size, Point, InkCanvasNextOptions)`

初始化 `InkCanvasNext` 类的新实例。

```csharp
public InkCanvasNext(Size canvasSize, Point initialOffset, InkCanvasNextOptions? options = null);
```

#### 参数

| 参数 | 类型 | 说明 |
| --- | --- | --- |
| `canvasSize` | `Size` | 内层墨迹画布尺寸，单位为内容 DIP；文档背景页定位在该矩形内 |
| `initialOffset` | `Point` | 初始视口左上角在内容坐标中的位置，单位为内容 DIP |
| `options` | `InkCanvasNextOptions` | 构造期选项；为 `null` 时使用默认值 |

#### 备注

选项只在创建时读取，创建后不可变。控件加入可视树并完成布局后，`ViewportSize` 与四侧边缘提示才返回有效值。

## 属性

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `CanRedo` | `bool` | 获取一个值，该值指示是否可以重做；只读依赖项属性 |
| `CanUndo` | `bool` | 获取一个值，该值指示是否可以撤销；只读依赖项属性 |
| `CanvasSize` | `Size` | 获取或设置画布当前尺寸，单位为内容 DIP；随内容扩展而增大，写入时把视图限制到新边界 |
| `CurrentScale` | `double` | 获取或设置当前缩放比例；值限制在 `MinScale` 与 `MaxScale` 之间，偏移随之收进有效范围 |
| `CurrentView` | `View` | 获取或设置当前视口；读取屏幕上的视图，赋值时限制缩放与偏移并补足画布 |
| `DrawingAttributes` | `DrawingAttributesNext` | 获取或设置当前工具设置；默认双向绑定，写入时归一化并应用到编辑模式与笔触属性 |
| `EraserDiameter` | `double` | 获取或设置单指面积擦直径，单位为视口 DIP；初值取自构造期选项 |
| `EraserLabel` | `string?` | 获取或设置橡皮反馈圆显示的文本；`null` 或空字符串时不显示 |
| `HasSelection` | `bool` | 获取一个值，该值指示当前是否有选中的墨迹 |
| `IsGestureActive` | `bool` | 获取一个值，该值指示是否有触摸序列、合成触点或原生笔捕获在途 |
| `IsReadOnly` | `bool` | 获取或设置只读模式；只读时输入不改动墨迹与选区，平移和缩放仍可用 |
| `OffsetX` | `double` | 获取或设置视口左边缘相对内容原点的水平偏移，单位为视口 DIP |
| `OffsetY` | `double` | 获取或设置视口上边缘相对内容原点的垂直偏移，单位为视口 DIP |
| `PenInverted` | `bool` | 获取或设置反转笔是否按下；按下期间 `ActiveEditingMode` 取 `InvertedMode`，笔抬起时由输入路径复位 |
| `SelectedCount` | `int` | 获取当前选中的笔触数 |
| `SelectedStrokes` | `IReadOnlyList<Stroke>` | 获取当前选中墨迹的只读快照；笔画实例与画布共享 |
| `SelectionBounds` | `Rect` | 获取选区包围盒，内容坐标；无选区时为 `Rect.Empty` |
| `CanPaste` | `bool` | 获取剪贴板是否有可粘贴的墨迹；只读时为 `false` |
| `Strokes` | `StrokeCollection` | 获取或设置墨迹集合；赋值会替换墨迹、结束在途手势、清空选区与盖章状态、清空激光轨迹与历史，并把画布扩展到容纳全部笔画 |
| `UseDefaultCommands` | `bool` | 获取或设置控件是否接管键盘；默认 `false`，不影响命令的可用性 |
| `ViewportSize` | `Size` | 获取当前视口尺寸，单位为 DIP；布局完成前为 0 |
| `ActiveEditingMode` | `InkCanvasNextMode?` | 获取当前生效的编辑模式；反转笔按下时取 `InvertedMode`，`InvertedMode` 为 `null` 时返回 `null`；只读或面积擦工具时取 `Mode` |
| `MoveEnabled` | `bool` | 获取或设置是否允许拖动选区；默认 `true` |
| `ResizeEnabled` | `bool` | 获取或设置是否允许缩放选区；默认 `true` |
| `RotateEnabled` | `bool` | 获取或设置是否允许旋转选区；默认 `true` |
| `DefaultStylusPointDescription` | `StylusPointDescription` | 获取或设置新笔画的点属性描述；默认只含 X/Y/压力，赋 `null` 抛异常 |
| `DefaultPenColor` | `Color` | 获取普通画笔的默认颜色 `#E6E6E6`；静态属性 |

`StrokesProperty`：标识 `Strokes` 依赖项属性的 `DependencyProperty` 字段。

## 方法

| 方法 | 说明 |
| --- | --- |
| `Undo()` | 撤销上一步墨迹变更 |
| `Redo()` | 重做上一步墨迹变更 |
| `CopySelected()` | 将选中的墨迹复制到剪贴板，返回是否成功 |
| `CutSelected()` | 将选中的墨迹剪切到剪贴板，返回是否成功 |
| `Paste(Point)` | 把剪贴板墨迹粘贴到指定点，内容包围盒左上角与点重合，返回是否成功 |
| `DeleteSelected()` | 删除选中的墨迹 |
| `Select(StrokeCollection?)` | 选中指定笔画并切到选择模式；`null` 或空集合清空选区 |
| `SetSelectedColor(Color)` | 设置选中笔画的颜色，一次调用记一步撤销；无选区或颜色未变时不记 |
| `SetSelectedThickness(double)` | 设置选中笔画的宽与高，单位为 DIP；非正值或非有限值忽略，越界值夹到 `DrawingAttributes` 允许范围 |
| `HitTestSelection(Point)` | 判断内容坐标点在选区的哪个部位；无选区或该部位被禁用时返回 `None` |
| `StampCloneAt(Point)` | 以指定点为副本包围盒中心，克隆当前选区 |
| `StampPasteAt(Point)` | 以指定点为副本包围盒中心，粘贴剪贴板墨迹，返回是否成功 |
| `PanViewport(Vector)` | 按视口位移平移视图，不补足画布余量 |
| `ZoomTo(double, Point?)` | 缩放到指定比例，锚点默认为视口中心 |
| `FitToView(Rect, double)` | 把内容矩形等比装进视口并居中 |
| `GetSelectionScreenBounds(Visual)` | 返回选区包围盒在指定坐标系中的矩形；无选区时返回 `null` |
| `GetCanvasViewportBounds(UIElement)` | 返回可见视口在指定坐标系中的矩形 |
| `EnsureStrokesFit()` | 把画布扩展到容纳全部笔画；左/上越界时平移内容 |
| `EnsureStrokesVisible(StrokeCollection)` | 在笔画包围盒未完全进入可见内容区域时平移到视口中心 |
| `ResetTouchState()` | 重置当前触摸状态并释放所有触摸捕获 |
| `SwapHistory(out HistorySnapshot?, HistorySnapshot?)` | 交换撤销与重做历史栈，旧栈由 `out` 参数返回 |
| `SetDocumentPage(ImageSource?, Rect?)` | 设置或清除文档页面背景图像 |
| `ClearMultiTouchVisuals()` | 清空在途多指笔画的视觉与笔迹 |
| `IsEdgeHintVisible(EdgeScrollSide)` | 返回指定侧当前是否应显示边缘提示 |
| `ScrollEdgeClear(EdgeScrollSide)` | 平移画布直到指定侧热区内没有笔画 |

### 方法详情

#### `bool CopySelected()` / `bool CutSelected()`

返回值：剪贴板写入成功时为 `true`；剪贴板被占用等失败情况为 `false`。

#### `bool StampPasteAt(Point point)`

| 参数 | 类型 | 说明 |
| --- | --- | --- |
| `point` | `Point` | 副本包围盒的中心，单位为视口 DIP |

返回值：剪贴板包含墨迹并成功落章时为 `true`。

#### `bool Paste(Point point)`

| 参数 | 类型 | 说明 |
| --- | --- | --- |
| `point` | `Point` | 粘贴位置，内容坐标；剪贴板内容的包围盒左上角与点重合 |

返回值：剪贴板包含墨迹并成功粘贴时为 `true`。只读时为 `false`。

#### `void Select(StrokeCollection? strokes)`

只读时不变。模式不是 `Select` 时先切换，再设置选区；选区变化前发 `SelectionChanging`，取消时保留原选区。

#### `SelectionHitResult HitTestSelection(Point point)`

手柄优先于选区内部，命中多个手柄时取内容距离最近的一个，距离相等取角；选框短边小于 `SmallSelectionScreenSize` 时内部归拖动，否则框内距边 `HandleInnerGrab` 以内也算手柄。`MoveEnabled`、`ResizeEnabled`、`RotateEnabled` 关闭时对应部位返回 `None`。

#### `void FitToView(Rect contentRect, double margin = 0)`

| 参数 | 类型 | 说明 |
| --- | --- | --- |
| `contentRect` | `Rect` | 要装入视口的内容矩形，单位为内容 DIP |
| `margin` | `double` | 视口 DIP 边距，默认 0 |

#### `void ZoomTo(double scale, Point? viewportAnchor = null)`

| 参数 | 类型 | 说明 |
| --- | --- | --- |
| `scale` | `double` | 目标缩放比例，限制在 `MinScale` 与 `MaxScale` 之间 |
| `viewportAnchor` | `Point?` | 视口坐标中的缩放锚点；为 `null` 时取视口中心 |

#### `void SetDocumentPage(ImageSource? page, Rect? fitBox)`

| 参数 | 类型 | 说明 |
| --- | --- | --- |
| `page` | `ImageSource` | 背景页图像；为 `null` 时清除背景 |
| `fitBox` | `Rect?` | 背景页在内容坐标中的等比适配盒，决定背景的位置与尺寸；越出左/上边界时平移内容 |

页面与适配盒和当前显示一致时不作改动。

#### `void SwapHistory(out HistorySnapshot? old, HistorySnapshot? @new)`

在多页之间保存与恢复撤销历史。`old` 接收交换前的历史，`@new` 为传入的目标历史，为 `null` 时新历史为空。`HistorySnapshot.Position` 表示当前指针位置。交换前会取消在途线擦并封口擦除批次。

## 事件

| 事件 | 类型 | 说明 |
| --- | --- | --- |
| `CanRedoChanged` | `EventHandler<DependencyPropertyChangedEventArgs>` | `CanRedo` 变化时触发 |
| `CanUndoChanged` | `EventHandler<DependencyPropertyChangedEventArgs>` | `CanUndo` 变化时触发 |
| `StrokesChanged` | `EventHandler<InkCanvasStrokesChangedEventArgs>` | 墨迹增删、选区变换或选中笔画属性变化时触发 |
| `OperationCompleted` | `EventHandler<InkCanvasOperationEventArgs>` | 墨迹新增或擦除周期结束时触发；撤销与重做不触发 |
| `DrawingAttributesChanged` | `EventHandler` | `DrawingAttributes` 变化时触发；同值写入不触发 |
| `SelectionChanged` | `EventHandler` | 选中内容变化时触发 |
| `ViewOrSelectionChanged` | `EventHandler` | 视口偏移、缩放或选区包围盒变化，供工具栏跟随 |
| `EdgeHintsChanged` | `EventHandler` | 四侧边缘提示的显示状态变化，供宿主刷新提示元素 |
| `ContentShifted` | `EventHandler<InkCanvasContentShiftedEventArgs>` | 左/上扩展后内容整体平移时触发 |
| `ActiveEditingModeChanged` | `EventHandler` | 当前生效的编辑模式变化时触发 |
| `SelectionChanging` | `EventHandler<SelectionChangingEventArgs>` | 选区变化前触发；可取消或改写集合 |
| `SelectionMoving` | `EventHandler<SelectionEditingEventArgs>` | 选区移动结束前触发；可取消或改写目标矩形 |
| `SelectionMoved` | `EventHandler` | 选区移动完成后触发 |
| `SelectionResizing` | `EventHandler<SelectionEditingEventArgs>` | 选区缩放或旋转结束前触发；可取消或改写目标矩形 |
| `SelectionResized` | `EventHandler` | 选区缩放或旋转完成后触发 |
| `StrokeErasing` | `EventHandler<StrokeErasingEventArgs>` | 删除笔画前触发；可取消 |
| `StrokesReplaced` | `EventHandler<StrokesReplacedEventArgs>` | 墨迹集合被替换时触发 |

## 字段

`InkCanvasNext` 上的常量：

| 字段 | 值 | 说明 |
| --- | --- | --- |
| `MinScale` | 0.1 | 最小缩放比例 |
| `MaxScale` | 10 | 最大缩放比例 |
| `WheelZoomFactor` | 1.1 | 滚轮与缩放命令每格使用的倍数 |
| `WheelDelta` | 120 | 滚轮一格的事件增量 |
| `ScrollStep` | 25 | 滚轮横滚一步的内容 DIP，乘缩放后为视口位移 |
| `DefaultPressure` | 0.5 | 笔画采样点的默认压感 |
| `SelectionToolbarGap` | 8 | 选区工具栏与选区之间的间距，单位为视口 DIP |

选区常量：

| 字段 | 值 | 说明 |
| --- | --- | --- |
| `HandleHitRadius` | 24 | 手柄命中半径，视口 DIP |
| `RotateHitScreenRadius` | 28 | 旋转手柄命中半径，视口 DIP |
| `LassoPointDistance2` | 16 | 套索采样点间距的平方，视口 DIP 的平方 |
| `LassoHitPercentage` | 50 | 笔画点落入套索的百分比阈值，0~100 |
| `MinSelectionScale` | 0.05 | 手柄单轴缩放因子的绝对值下限 |
| `SelectionMoveThreshold` | 6 | 拖动与缩放起点要越过的位移，视口 DIP |
| `FlipHysteresis` | 8 | 跨锚点翻转的磁滞窗口，视口 DIP |
| `SmallSelectionScreenSize` | 48 | 选框短边小于此值时内部归拖动，视口 DIP |
| `HandleInnerGrab` | 12 | 大框内距边此值以内仍算手柄，视口 DIP |
| `RotateSnapStep` / `RotateSnapTolerance` | 15 / 3 | 旋转吸附步长与容差，度 |
| `SelectionArrowStep` / `SelectionArrowStepShift` | 1 / 10 | 方向键微调步长，视口 DIP |
| `SelectionDuplicateOffset` | 10 | 复制副本相对原选区的偏移，视口 DIP |

形状常量：

| 字段 | 值 | 说明 |
| --- | --- | --- |
| `ShapeMinStrokeWidth` | 1.0 | 形状描边的最小宽度，内容 DIP |
| `ShapeCommitMinDistance` | 4 | 落笔提交形状的最小位移，内容 DIP |
| `CircleSegments` | 64 | 圆形近似的线段数 |
| `SolidRimRatio` | 0.3 | 圆锥与圆柱底面椭圆的纵半轴与横半轴之比 |
| `CubeDepthRatio` | 1/3 | 正方体深度偏移相对正面短边之比 |
| `ArrowHeadLengthFactor` | 0.25 | 箭头头部长度相对箭杆长度的比例 |
| `ArrowHeadMaxLength` | 24 | 箭头头部长度上限，内容 DIP |
| `ArrowHeadAngle` | π/6 | 箭翼相对箭杆的夹角，弧度 |
| `ShapeSnapAngle` | π/4 | 线段、射线、直线与箭头按住 Shift 时的角度吸附步长，弧度 |
| `ParabolaMaxParameter` | 2.0 | 抛物线参数方程自变量 t 的上限（对称取 -t ~ t），曲线沿轴延伸 4 倍焦距 |

选项与设置使用的常量见各选项类型小节。

## 枚举

### `InkCanvasNextMode` 枚举

表示编辑模式。

```csharp
public enum InkCanvasNextMode
{
    Ink, EraseStroke, EraseArea, Select, Shape, Laser
}
```

| 成员 | 说明 |
| --- | --- |
| `Ink` | 使用当前笔触属性绘制墨迹 |
| `EraseStroke` | 按笔画擦除墨迹 |
| `EraseArea` | 按区域擦除墨迹 |
| `Select` | 选择墨迹笔画 |
| `Shape` | 绘制形状，种类由 `ShapeKind` 决定 |
| `Laser` | 播放激光笔轨迹，不写入墨迹集合 |

### `ShapeKind` 枚举

表示形状工具的种类。

```csharp
public enum ShapeKind
{
    Segment, Ray, Line, Arrow, Rectangle, Circle, DashedLine,
    CoordinateSystem, Ellipse, Hyperbola, Parabola, Cone, Cylinder, Cube
}
```

| 成员 | 说明 |
| --- | --- |
| `Segment` | 绘制线段，起点到终点；Shift 吸附到 45° |
| `Ray` | 绘制射线，起点为端点、沿起点到终点方向延伸，绘制总长取 `LineScreenLength`；Shift 吸附到 45° |
| `Line` | 绘制直线，过起终两点，绘制总长取 `LineScreenLength` 并以两点中点为中心；Shift 吸附到 45° |
| `Arrow` | 绘制箭头，起点为尾、终点为头；Shift 吸附到 45° |
| `Rectangle` | 绘制矩形，起点与终点为对角点；Shift 约束为正方形 |
| `Circle` | 绘制圆形，起点为圆心、终点决定半径 |
| `DashedLine` | 起点到终点按固定段长分段的虚线，提交为多段实线笔画 |
| `CoordinateSystem` | 平面直角坐标系；起点为原点，水平与竖直半轴长取终点位移的绝对值，正方向带箭头 |
| `Ellipse` | 椭圆；起点为中心，终点相对起点的水平与竖直位移绝对值为两个半轴长 |
| `Hyperbola` | 横向双曲线的左右两支；起点为中心，终点相对起点的水平与竖直位移绝对值为实半轴与虚半轴 |
| `Parabola` | 抛物线；起点为顶点，终点为焦点，轴沿顶点到焦点方向 |
| `Cone` | 圆锥轮廓；起点为顶点，终点为右母线与底面的交点，底面圆心在起点正下方 |
| `Cylinder` | 圆柱轮廓；起点为上底面圆心，终点为右母线与下底面的交点 |
| `Cube` | 正方体线框；起点与终点为正面的对角点，深度向右上；Shift 约束为正方形 |

形状提交为普通 `Stroke`：线段、射线与直线各 2 点，箭头 5 点（末端回描），矩形 5 点闭合，圆与椭圆 `CircleSegments + 1` 点闭合，坐标系 4 笔（两轴 + 两箭头），双曲线 2 笔，抛物线 `CircleSegments + 1` 点，圆锥 1 笔闭合（顶点、右缘、前半弧），圆柱 2 笔（顶面椭圆、左棱下行接前半弧再右棱上行），正方体 5 笔（前面矩形、背面可见棱、三条连接棱）；点压力取 `DefaultPressure`，`FitToCurve` 与 `IsHighlighter` 均为 `false`。

`ShapeDrawFocus` 开启时圆锥曲线在曲线笔画后附加焦点：单点笔画，视觉大小随笔画粗细；椭圆焦点在长轴上，双曲线焦点在实轴上，抛物线焦点即终点，与曲线一起提交与撤销。

标记与隐藏线均随形状一起提交与撤销：`ShapeDrawCenter` 在圆心补单点标记；`ShapeDrawAsymptote` 补双曲线两条渐近线，端点取分支同水平延伸；`ShapeDrawCylinderBaseCenter` 与 `ShapeDrawConeBaseCenter` 在底面圆心补单点标记；`ShapeCylinderDashed`、`ShapeConeDashed` 与 `ShapeCubeDashed` 把圆柱与圆锥的背面半弧、正方体的背面两棱与连接棱以虚线绘制，预览显示虚线，提交时按 `ShapeDashLength` 与 `ShapeDashGap` 切分为实段笔画。

### `StampAction` 枚举

表示盖章动作。

| 成员 | 说明 |
| --- | --- |
| `None` | 无盖章动作 |
| `Clone` | 克隆选区墨迹 |
| `Paste` | 粘贴剪贴板中的墨迹 |

### `SelectionDragMode` 枚举

表示在空白处拖动创建选区的方式。

| 成员 | 说明 |
| --- | --- |
| `Lasso` | 套索圈选 |
| `Rectangle` | 对角线矩形框选 |

### `MouseWheelAction` 枚举

表示鼠标滚轮的动作模式。

| 成员 | 说明 |
| --- | --- |
| `Scroll` | 滚动画布 |
| `Zoom` | 缩放画布 |
| `None` | 忽略鼠标滚轮 |

### `EdgeScrollSide` 枚举

表示视口四侧的边缘热区。

| 成员 | 说明 |
| --- | --- |
| `Top` | 上侧 |
| `Bottom` | 下侧 |
| `Left` | 左侧 |
| `Right` | 右侧 |

### `SelectionHitResult` 枚举

表示 `HitTestSelection` 的命中部位。

| 成员 | 说明 |
| --- | --- |
| `None` | 未命中 |
| `TopLeft` / `Top` / `TopRight` | 左上角、上边中点、右上角手柄 |
| `Right` / `BottomRight` / `Bottom` / `BottomLeft` / `Left` | 右边中点、右下角、下边中点、左下角、左边中点手柄 |
| `Selection` | 选区内部 |
| `Rotate` | 旋转手柄 |

### `InkCanvasOperation` 枚举

表示一次工具操作的种类。

| 成员 | 说明 |
| --- | --- |
| `Stroke` | 一笔书写完成 |
| `Erase` | 一次擦除手势结束 |

## 相关类型

### `DrawingAttributesNext` 类

表示当前工具设置。读写 `DrawingAttributes` 时取副本，外部修改持有的实例不影响画布。所有属性为 `init` 访问器，使用 `with` 生成新值。

```csharp
public sealed record DrawingAttributesNext
{
    public InkCanvasNextMode Mode { get; init; }
    public InkCanvasNextMode? InvertedMode { get; init; }
    public ShapeKind ShapeKind { get; init; }
    public StampAction Stamp { get; init; }
    public DrawingAttributes DrawingAttributes { get; init; }
}
```

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Mode` | `InkCanvasNextMode` | 获取或设置编辑模式，默认 `Ink` |
| `InvertedMode` | `InkCanvasNextMode?` | 获取或设置反转笔模式；`null` 表示不改墨迹，默认 `EraseStroke`；仅支持 `Ink`、`EraseStroke`、`EraseArea`，其他值取 `EraseStroke` |
| `ShapeKind` | `ShapeKind` | 获取或设置形状种类，默认 `Line`；非形状模式保留上次选择 |
| `Stamp` | `StampAction` | 获取或设置盖章动作，默认 `None` |
| `DrawingAttributes` | `DrawingAttributes` | 获取或设置笔触属性；写入时克隆，均为 `init` |

`Mode`、`ShapeKind` 或 `Stamp` 取未定义枚举值时分别取 `Ink`、`Line` 与 `None`；`Mode` 非 `Ink` / `Select` 时 `Stamp` 取 `None`。荧光笔是笔触属性：`DrawingAttributes.IsHighlighter` 为 `true` 时外观由调用方提供的 `DrawingAttributes` 决定，控件不内置颜色与宽度。

### `View` 结构

表示视口值，缩放与两个偏移均为内容坐标系中的量。

```csharp
public readonly record struct View(double Scale, double OffsetX, double OffsetY)
```

| 方法 | 说明 |
| --- | --- |
| `ToViewport(Point)` | 内容坐标转换为视口坐标 |
| `ToContent(Point)` | 视口坐标转换为内容坐标 |
| `ContentRect(Size)` | 视口在内容坐标系中覆盖的矩形；视口尺寸非正时为空 |
| `ZoomAt(Point, double)` | 以视口锚点缩放到指定比例 |
| `Pan(Vector)` | 按视口位移平移 |
| `Shifted(Vector)` | 内容整体平移后的视图：偏移同量抬高，屏幕位置不变 |
| `Clamp(Size, Size, double, double)` | 按内容尺寸、视口尺寸与缩放范围限制 |
| `Clamp(double, double)` | 按横纵最大偏移限制 |

### `InkCanvasNextOptions` 类

表示构造期选项。所有属性在初始化时校验并收拢越界值，创建后不可变。

| 属性 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `PalmEraseFingers` | `int` | 5 | 多指擦手指数阈值，取值 4 或 5 |
| `PalmMinWidth` | `double` | 150 | 手掌触点长边阈值，单位为视口 DIP |
| `PalmMinHeight` | `double` | 100 | 手掌触点短边阈值，单位为视口 DIP |
| `PalmClusterDistance` | `double` | 120 | 手掌判定与手掌簇的触点聚类距离，单位为视口 DIP |
| `EraserJoinDistance` | `double` | 120 | 面积擦新触点并入已有橡皮圆时，圆边缘外允许的距离，单位为视口 DIP |
| `TouchDisplacementThreshold` | `double` | 20 | 单指起笔位移阈值，单位为视口 DIP |
| `SimultaneousTouchWindow` | `int` | 100 | 多指近乎同时落下的时间窗口，毫秒；0 关闭同时落指判定 |
| `SimultaneousTouchMoveTolerance` | `double` | 12 | 多指同时落指允许的触点位移，单位为视口 DIP |
| `SimultaneousTouchGroupDistance` | `double` | 按主屏工作区派生 | 多指近乎同时落下时的位置分组距离，单位为视口 DIP；赋非正值或非有限值时同样取派生值 |
| `SimultaneousTouchGroupIgnorePositionMaxFingers` | `int` | 3 | 落指批次内忽略位置的前若干指上限，取值 1 ~ 3；1 表示不按位置合并 |
| `PanZoomDisplaceThreshold` | `double` | 36 | 双指平移锁定阈值，单位为视口 DIP |
| `PinchLockDistance` | `double` | 16 | 双指捏合锁定间距，单位为视口 DIP |
| `SmoothZoom` | `bool` | `true` | 双指缩放经指距滤波与软死区映射跟随；`false` 时按指距比例缩放 |
| `SmoothLag` | `double` | 0.05 | 双指缩放最大乘性滞后，取值 0.01 ~ 0.5；非有限值取默认值 |
| `MultiDrawFromDrawOnly` | `bool` | `true` | 多指书写只允许从单指绘制迁入；`false` 时不限来源状态 |
| `ViewTransformEnabled` | `bool` | `true` | 手势是否可进入视口变换；`false` 时多指各自执行当前工具，达到掌擦触点数仍转掌擦 |
| `TouchSpacingThreshold` | `double` | 按主屏工作区派生 | 触点间距阈值，单位为视口 DIP；赋非正值或非有限值时同样取派生值 |
| `EdgeScrollTopThreshold` 等四侧 | `double` | 64 / 192 / 64 / 96 | 四侧热区宽度，单位为视口 DIP；0 关闭该侧 |
| `MaxHistoryCount` | `int` | 200 | 撤销历史容量；0 关闭历史 |
| `LaserLifetime` | `double` | 3 | 激光笔每个采样点的存活时间，单位秒；取值收进 0.5 ~ 10 |
| `WheelAction` | `MouseWheelAction` | `Scroll` | 滚轮行为 |
| `SelectionDragMode` | `SelectionDragMode` | `Lasso` | 空白处拖动创建选区的方式 |
| `ShapeDrawFocus` | `bool` | `true` | 圆锥曲线绘制焦点标记 |
| `LineScreenLength` | `double` | 主屏工作区宽度 | 直线与射线绘制的总长度，单位为视口 DIP；赋非正值或非有限值时取默认值 |
| `ShapeDrawCenter` | `bool` | `true` | 圆绘制圆心标记 |
| `ShapeDrawAsymptote` | `bool` | `true` | 双曲线绘制渐近线 |
| `ShapeDrawCylinderBaseCenter` | `bool` | `true` | 圆柱绘制底面圆心标记 |
| `ShapeDrawConeBaseCenter` | `bool` | `true` | 圆锥绘制底面圆心标记 |
| `ShapeCylinderDashed` | `bool` | `true` | 圆柱隐藏轮廓以虚线绘制 |
| `ShapeConeDashed` | `bool` | `true` | 圆锥隐藏轮廓以虚线绘制 |
| `ShapeCubeDashed` | `bool` | `true` | 正方体隐藏棱以虚线绘制 |
| `Eraser` | `EraserParameters` | — | 橡皮参数 |
| `Taper` | `TaperParameters` | — | 笔锋参数 |
| `Pen` | `PenParameters` | — | 手写笔参数 |

常用常量：

| 常量 | 值 | 说明 |
| --- | --- | --- |
| `GestureMin` / `GestureMax` | 1 / 200 | 手势阈值共同范围，单位为视口 DIP |
| `PalmEraseFingersMin` / `PalmEraseFingersMax` / `PalmEraseFingersDefault` | 4 / 5 / 5 | 多指擦手指数阈值范围与默认值 |
| `PalmMinWidthMin` / `PalmMinWidthMax` / `PalmMinWidthDefault` | 100 / 400 / 150 | 手掌长边阈值范围与默认值，单位为视口 DIP |
| `PalmMinHeightMin` / `PalmMinHeightMax` / `PalmMinHeightDefault` | 60 / 300 / 100 | 手掌短边阈值范围与默认值，单位为视口 DIP |
| `PalmClusterDistanceMin` / `PalmClusterDistanceMax` / `PalmClusterDistanceDefault` | 60 / 200 / 120 | 手掌聚类距离范围与默认值，单位为视口 DIP |
| `EraserJoinDistanceMin` / `EraserJoinDistanceMax` / `EraserJoinDistanceDefault` | 0 / 400 / 120 | 面积擦并入距离范围与默认值，单位为视口 DIP |
| `TouchDisplacementThresholdDefault` | 20 | 单指起笔位移默认值 |
| `SimultaneousTouchWindowDefault` / `SimultaneousTouchWindowMin` / `SimultaneousTouchWindowMax` | 100 / 0 / 500 | 多指同时落指时间窗口默认值与范围，毫秒 |
| `SimultaneousTouchMoveToleranceDefault` / `SimultaneousTouchMoveToleranceMin` | 12 / 0 | 多指同时落指允许位移默认值与下限，视口 DIP |
| `SimultaneousTouchGroupIgnorePositionMaxFingersDefault` / `SimultaneousTouchGroupIgnorePositionMaxFingersMin` / `SimultaneousTouchGroupIgnorePositionMaxFingersMax` | 3 / 1 / 3 | 落指批次忽略位置的手指数上限默认值与范围 |
| `PanZoomDisplaceThresholdDefault` | 36 | 双指平移锁定阈值默认值 |
| `PinchLockDistanceDefault` | 16 | 双指捏合锁定间距默认值 |
| `SmoothZoomDefault` | `true` | 双指缩放指距滤波与软死区映射默认开关 |
| `SmoothLagMin` / `SmoothLagMax` / `SmoothLagDefault` | 0.01 / 0.5 / 0.05 | 双指缩放最大乘性滞后范围与默认值 |
| `MultiDrawFromDrawOnlyDefault` | `true` | 多指书写只从单指绘制迁入的默认值 |
| `ViewTransformEnabledDefault` | `true` | 手势变换视口的默认开关 |
| `ShapeDrawFocusDefault` | `true` | 圆锥曲线绘制焦点标记的默认开关 |
| `ShapeDrawCenterDefault` / `ShapeDrawAsymptoteDefault` / `ShapeDrawCylinderBaseCenterDefault` / `ShapeDrawConeBaseCenterDefault` / `ShapeCylinderDashedDefault` / `ShapeConeDashedDefault` / `ShapeCubeDashedDefault` | `true` | 圆心、渐近线、底面圆心标记与隐藏轮廓虚线的默认开关 |
| `SelectionDragModeDefault` | `Lasso` | 空白处拖动创建选区的默认方式 |
| `DistanceThresholdFactor` | 0.9 / 0.3 | 触点间距阈值相对主屏工作区宽度的比例，DEBUG 与 RELEASE |
| `EdgeScrollTopDefault` / `EdgeScrollBottomDefault` / `EdgeScrollLeftDefault` / `EdgeScrollRightDefault` | 64 / 192 / 64 / 96 | 四侧热区默认值，单位为视口 DIP |
| `EdgeScrollThresholdMin` / `EdgeScrollThresholdMax` | 0 / 1000 | 热区宽度范围，单位为视口 DIP |
| `MaxHistoryCountDefault` / `MaxHistoryCountMin` / `MaxHistoryCountMax` | 200 / 0 / 1000 | 撤销历史默认值与范围 |
| `LaserLifetimeMin` / `LaserLifetimeMax` / `LaserLifetimeDefault` | 0.5 / 10 / 3 | 激光笔轨迹存活时间范围与默认值，单位秒 |

### `EraserParameters` 类

表示橡皮参数，单位为视口 DIP；`PalmSizeAdjustDuration` 单位为毫秒，`MinLogicalDiameter` 与 `RebuildThreshold` 单位为内容 DIP。

| 属性 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Diameter` | `double` | 75 | 面积擦直径，单位为视口 DIP |
| `PalmExtra` | `double` | 8 | 掌擦与多指擦在触点包络外的外扩量，单位为视口 DIP |
| `PalmBaseDiameter` | `double` | 75 | 掌擦面积分档的基础直径，按手掌簇包围盒对角线分档放大，单位为视口 DIP |
| `PalmMinDiameter` | `double` | 120 | 掌擦最小直径，单位为视口 DIP |
| `PalmSizeAdjustDuration` | `int` | 100 | 掌擦开始后随触点调整直径的时长，单位为毫秒 |
| `MinLogicalDiameter` | `double` | 1 | 缩放后逻辑直径下限，单位为内容 DIP |
| `RebuildThreshold` | `double` | 0.5 | 逻辑直径变化超过此值时重建命中测试器，单位为内容 DIP |

常用常量：`DiameterDefault` 75，`DiameterMin` 1，`DiameterMax` 400，`PalmExtraDefault` 8，`PalmExtraMin` 0，`PalmExtraMax` 100，`PalmBaseDiameterDefault` 75，`PalmBaseDiameterMin` 40，`PalmBaseDiameterMax` 150，`PalmMinDiameterDefault` 120，`PalmMinDiameterMin` 40，`PalmMinDiameterMax` 300，`PalmSizeAdjustDurationDefault` 100，`PalmSizeAdjustDurationMin` 0，`PalmSizeAdjustDurationMax` 500，`MinLogicalDiameterDefault` 1，`MinLogicalDiameterMin` 0.1，`MinLogicalDiameterMax` 10，`RebuildThresholdDefault` 0.5，`RebuildThresholdMin` 0.01，`RebuildThresholdMax` 10。

### `TaperParameters` 类

表示笔锋参数。

| 属性 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `Enabled` | `bool` | `true` | 笔画末端渐细开关 |
| `Points` | `int` | 8 | 末端渐细的采样点数，取值 2~40 |
| `Wet` | `bool` | `true` | 书写过程中显示渐细；关闭后湿墨按无笔锋绘制，落笔后的笔锋保留 |

常用常量：`EnabledDefault` `true`，`WetDefault` `true`，`PointsDefault` 8，`PointsMin` 2，`PointsMax` 40。

### `PenParameters` 类

表示手写笔参数。

| 属性 | 类型 | 默认 | 说明 |
| --- | --- | --- | --- |
| `UseDevicePressure` | `bool` | `true` | 手写笔按设备压力改变粗细；设备支持压力且开启时自绘笔画采样点取换算压力，否则固定为 `DefaultPressure`（0.5） |
| `HoverCursor` | `bool` | `true` | 手写笔悬停时显示笔尖圆环 |
| `BarrelErase` | `bool` | `true` | 按住笔杆按钮时暂不落墨 |

常用常量：`UseDevicePressureDefault`、`HoverCursorDefault`、`BarrelEraseDefault` 均为 `true`。

### `HistorySnapshot` 类

表示撤销与重做历史栈快照。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Position` | `int` | 当前指针位置；之前的条目为可撤销项，之后的条目为可重做项 |

### `InkCanvasStrokesChangedEventArgs` 类

`StrokesChanged` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Added` | `IReadOnlyList<Stroke>` | 新增的笔画；无新增时为空列表 |
| `Removed` | `IReadOnlyList<Stroke>` | 移除的笔画；无移除时为空列表 |
| `TransformOnly` | `bool` | 选区变换或选中笔画属性变化时为 `true`，此时无笔画增删 |

### `InkCanvasContentShiftedEventArgs` 类

`ContentShifted` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Offset` | `Vector` | 内容在内容坐标中的平移量 |
| `Strokes` | `StrokeCollection` | 被平移的墨迹集合，用于判定内容归属 |

### `SelectionChangingEventArgs` 类

`SelectionChanging` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Strokes` | `IReadOnlyList<Stroke>` | 即将选中的笔画；可改写，置 `null` 按空集合处理 |
| `Cancel` | `bool` | 置 `true` 时保留原选区 |

### `SelectionEditingEventArgs` 类

`SelectionMoving` 与 `SelectionResizing` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `OldRectangle` | `Rect` | 手势开始时的选区包围盒，内容坐标 |
| `NewRectangle` | `Rect` | 手势结束时的目标包围盒，内容坐标；可改写，宽或高非正时忽略 |
| `Cancel` | `bool` | 置 `true` 时回滚整段变换 |

### `StrokeErasingEventArgs` 类

`StrokeErasing` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Stroke` | `Stroke` | 即将删除的笔画 |
| `Cancel` | `bool` | 置 `true` 时保留该笔画 |

### `StrokesReplacedEventArgs` 类

`StrokesReplaced` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `NewStrokes` | `StrokeCollection` | 新的墨迹集合 |
| `PreviousStrokes` | `StrokeCollection` | 替换前的墨迹集合 |

### `InkCanvasOperationEventArgs` 类

`OperationCompleted` 的载荷。

| 属性 | 类型 | 说明 |
| --- | --- | --- |
| `Operation` | `InkCanvasOperation` | 完成的操作种类 |
| `DrawingAttributes` | `DrawingAttributesNext` | 完成该次操作时的工具设置 |

### `InkCanvasNextCommands` 类

表示画布的默认命令。命令在构造期与控件绑定，可用性由画布状态决定，与 `UseDefaultCommands` 无关。

| 命令 | 默认按键 | 可用条件 |
| --- | --- | --- |
| `Undo` | `Ctrl+Z` | 可撤销且非只读 |
| `Redo` | `Ctrl+Y`、`Ctrl+Shift+Z` | 可重做且非只读 |
| `Delete` | `Delete` | 有选区且非只读 |
| `Copy` | `Ctrl+C` | 有选区 |
| `Cut` | `Ctrl+X` | 有选区且非只读 |
| `Paste` | `Ctrl+V` | 剪贴板有墨迹且非只读 |
| `Cancel` | `Esc` | 始终可执行 |
| `ZoomIn` | `Ctrl+=`、`Ctrl+小键盘 +` | 始终可执行 |
| `ZoomOut` | `Ctrl+-`、`Ctrl+小键盘 -` | 始终可执行 |
| `ActualSize` | `Ctrl+0`、`Ctrl+小键盘 0` | 始终可执行 |
| `SelectAll` | `Ctrl+A` | 有笔画且非只读 |
| `Deselect` | 无 | 有选区 |
| `RotateClockwise` | 无 | 有选区且非只读 |
| `RotateCounterClockwise` | 无 | 有选区且非只读 |
| `FlipHorizontal` | 无 | 有选区且非只读 |
| `FlipVertical` | 无 | 有选区且非只读 |
| `NudgeLeft` | `Left`、`Shift+Left` | 有选区且非只读 |
| `NudgeRight` | `Right`、`Shift+Right` | 有选区且非只读 |
| `NudgeUp` | `Up`、`Shift+Up` | 有选区且非只读 |
| `NudgeDown` | `Down`、`Shift+Down` | 有选区且非只读 |
| `Duplicate` | `Ctrl+D` | 有选区且非只读 |

`ZoomIn` / `ZoomOut` 以视口中心为锚点，一步为 `WheelZoomFactor`；`ActualSize` 回到 100%。宿主把命令挂到工具栏按钮时，`CommandTarget` 必须指向画布。

`Cancel` 在有选区时先清空选区，再取消在途手势与盖章；`Deselect` 只清空选区。旋转与翻转绕选区中心，一个命令一步撤销；方向键微调按 `SelectionArrowStep` 与 `SelectionArrowStepShift` 折成内容位移；`Duplicate` 按 `SelectionDuplicateOffset` 偏移副本并把它设为选区。

### `StrokeCollectionExtension` 类

提供墨迹的导出、缩略图渲染与边界计算。

| 成员 | 说明 |
| --- | --- |
| `DefaultCanvasColor` | 未指定画布底色时导出使用的颜色，静态属性 |
| `Render(StrokeCollection, DpiScale, int, Color?, ImageSource?, Rect?)` | 返回按缩放比例渲染的冻结位图 |
| `ExportPng(StrokeCollection, string, DpiScale, int, Color?, ImageSource?, Rect?)` | 按缩放比例导出 PNG 文件 |
| `PreviewEmpty(Color?)` | 返回空页缩略图 |
| `Preview(StrokeCollection, ImageSource?, Rect?, Color?)` | 返回页面缩略图与内容变换，可在后台线程调用 |
| `ImageBounds(Rect, ImageSource)` | 返回背景图在内容坐标中的显示矩形，等比装进适配盒并在盒内居中 |
| `ContentBounds(StrokeCollection, ImageSource?, Rect?)` | 返回导出裁剪框；内容为空时使用固定画布尺寸并留出边距 |

### `PreviewFit` 结构

表示内容坐标到缩略图坐标的变换。

```csharp
public readonly record struct PreviewFit(double Scale, double OffsetX, double OffsetY)
```

| 方法 | 说明 |
| --- | --- |
| `ToPreview(Point)` | 内容点映射到缩略图 |
| `ToPreview(Rect)` | 内容矩形映射到缩略图 |
| `Rebase(Vector)` | 内容整体平移后的等效变换 |

### `PreviewResult` 结构

表示缩略图位图与内容变换；内容边界为空时 `Fit` 为 `null`。

```csharp
public readonly record struct PreviewResult(RenderTargetBitmap Bitmap, PreviewFit? Fit);
```

## 备注

### 集成

- 把 `LightBoard/InkCanvasNext` 文件夹复制到目标项目并启用 WPF。
- 引用 NuGet 包 `DependencyPropertyGenerator`：`InkCanvasNext.Properties.cs` 与 `Core/Options/DrawingAttributesNext.cs` 中的依赖属性由它生成。
- 控件是 WPF 元素，公开成员只在 UI 线程使用。

```csharp
var canvas = new InkCanvasNext(canvasSize, initialOffset);
MainGrid.Children.Insert(0, canvas);
```

也可在 XAML 中声明，尺寸与偏移通过属性给出（`Size` 与 `Point` 支持类型转换器字面量）：

```xml
xmlns:ink="clr-namespace:InkCanvasNext"

<ink:InkCanvasNext x:Name="CanvasNext"
                   CanvasSize="5120,8640"
                   OffsetX="1920"
                   OffsetY="1080" />
```

XAML 路径使用默认构造期选项；需要自定义选项时仍在代码中构造。

### 坐标系

控件使用两套长度单位：

| 单位 | 用在哪里 |
| --- | --- |
| 内容 DIP | 笔画坐标、画布尺寸、选区包围盒、`SetDocumentPage` 的适配盒 |
| 视口 DIP | `OffsetX` / `OffsetY`、`ViewportSize`、手势阈值、`EraserDiameter`、热区宽度 |

换算关系为 `视口坐标 = 内容坐标 × CurrentScale − (OffsetX, OffsetY)`。内容尺寸乘 `CurrentScale` 之后才是它在视口中的尺寸。

内容坐标从 (0, 0) 起算。内容越过左/上边界，或空闲视口在左/上方向的余量不足半屏时，控件按整屏扩展画布并把墨迹、文档背景、激光轨迹与历史锚点整体向对应方向平移，同时抬高偏移；屏幕画面不动，`ContentShifted` 提供平移量供宿主同步依赖内容坐标的数据。右/下扩展只改画布尺寸，不移动墨迹。

### 视图生效

`CurrentView`、`CurrentScale`、`OffsetX`、`OffsetY` 的写入走同一条提交路径：

1. 非有限值丢弃。
2. 缩放夹到 `MinScale` 与 `MaxScale`，偏移夹进内容与视口决定的范围。
3. 按内容尺寸补画布；左/上补足会平移内容并抬高偏移，屏幕不动。
4. 偏移写进画布变换，缩放写进布局变换。
5. 与提交前不同时发一次 `ViewOrSelectionChanged`，按渲染帧合并。

约定：

- 写入是提案，不保证等于原值：越界的缩放与偏移会被夹，读回 `CurrentView` 才是生效值。
- `CurrentView` 读取的就是屏幕上的视图，手势期间逐帧变化，抬手没有第二次写入。
- 手势中的提交只补到盖住视口，不留余量；`CurrentView` 写入在空闲且不在边缘滚动时与回到 `Idle` 时各补一屏余量，`CurrentScale`、`OffsetX`、`OffsetY` 与 `PanViewport` 不预取余量。
- 内容整体平移后的偏移补偿不改变屏幕位置，内容坐标的迁移由 `ContentShifted` 通知。独立平移内容的入口（新增笔画越界、`EnsureStrokesFit`、选区变换提交、`SetDocumentPage`）不补发 `ViewOrSelectionChanged`；随视图提交触发的平移按视图变化合并通知。
- `ScrollEdgeClear` 的过渡终点必须落在画布内，越界时它自己先扩画布再过渡，不依赖提交时的限制。

### 工具设置

荧光笔是笔触属性，不是编辑模式。`DrawingAttributes` 的子项在写入与读取时都克隆，外部持有或修改实例不影响画布。切换编辑模式并清除印章时须显式设置 `Mode` 与 `Stamp`；`Stamp` 只在 `Ink` 与 `Select` 下保留。工具在会话创建时冻结，已有会话按冻结工具完成；手势中更改 `DrawingAttributes` 会放弃在途形状，切到非擦除工具时工具擦会话结束并结算橡皮，清空图章动作时清除全部待落章资格；离开选择模式后选区清空。激光笔轨迹由画布自绘，不进入 `Strokes`，不参与导出、缩略图、撤销与保存。

### 手写笔

触摸、鼠标与手写笔按“触摸 > 鼠标 > 手写笔”仲裁：高优先级按下时低优先级不落墨，在途笔迹放弃；高优先级抬起后，低优先级须重新按下。

- 可写状态下，普通手写笔经合成触点进入触摸状态机，与单指触摸行为一致；只读时手写笔不进入状态机。
- 反转笔仅在当前工具为 `Laser`、`EraseArea` 或 `InvertedMode` 为 `EraseArea` 时进入状态机：`Laser` 下播放轨迹，`EraseArea` 下按面积擦，其他设置下无输出。按下期间 `PenInverted` 为 `true`，`ActiveEditingMode` 取 `InvertedMode`（只读或面积擦工具下取 `Mode`）。
- 设备支持压力且开启 `UseDevicePressure` 时，笔画采样点压力取 `DevicePressure.Map` 换算值，湿墨与干墨按设备压力成形，不叠加尾部渐细；无可用设备压力时采样点压力为 `DefaultPressure`（0.5），湿墨在 `Taper.Enabled` 与 `Taper.Wet` 开启时尾部渐细，干墨按 `Taper.Enabled` 渐细。
- 按住笔杆按钮期间（`BarrelErase` 开启且非只读）按下手写笔不落墨。
- 悬停圆环直径跟随当前笔宽与缩放，按下、离开范围、触摸或鼠标输入、窗口失活时隐藏。

### 掌擦与多指擦

手掌触点由触点尺寸分类；由手掌触点激活的擦除为掌擦，由手指数量达到阈值激活的擦除为多指擦。两者共用擦除状态、参数与代码中的 `EraseSource.Palm`：

- 触点尺寸两个方向都在 20 ~ 2000 视口 DIP 内才参与判断；长边大于 `PalmMinWidth` 且短边大于 `PalmMinHeight` 的触点记为手掌。
- 离已有手掌触点不超过 `PalmClusterDistance` 的触点同样记为手掌；新触点与附近有效触点的面积和大于 `PalmMinWidth × PalmMinHeight` 时，这些候选触点一并记为手掌，附近没有候选触点时按普通触点处理。
- 手掌触点不计入手指数、指距与多指书写，只参与擦除几何；只读时不做手掌分类、掌擦与多指擦。
- 手掌落下即按掌擦处理，选择工具下落在选区内时忽略；与在屏手指并拢而并入原会话时，等手指全部抬起后转掌擦。空闲与候选态立即接管，绘制、多指、平移与工具擦除要等会话内手指全部抬起；选区手势要求全部触点都在选区外。
- 手指数达到 `PalmEraseFingers`（默认 5）、近乎同时落下且并拢（最大间距不超过触点间距阈值）时进入多指擦，擦除工具下达到该数量且近乎同时落下不限间距；擦除工具下多个擦除组的手指总数达到该数量、触点超距且各指近乎同时落下时，合并为单一多指擦会话。
- 面积擦按到橡皮圆距离小于 `max(EraserJoinDistance, 候选半径)` 并入最近会话；进入擦除 Active 时的多触点按同一规则分组；同时落下的多指在已有橡皮附近另起可重叠会话；落指批次位置分组对面积擦同样生效。
- 掌擦直径取面积直径与包络直径的较大者：面积直径按手掌簇包围盒对角线分档放大 `PalmBaseDiameter`，包围盒横向按触点宽度的一半外扩、纵向只取触点位置；包络直径取同会话全部触点（最多前 20 个）的视口质心到最远接触区距离乘二加 `PalmExtra`，接触半径只取触点宽度的一半；结果限制在 `PalmMinDiameter` 与 `EraserParameters.DiameterMax` 之间。直径计算不考虑触点高度；直径在擦除开始后的 `PalmSizeAdjustDuration` 内随触点调整，此后固定；手掌簇成员变化时在新中心重建命中测试器并重开调整窗口。
- 无手掌触点的多指擦直径：单指取 `EraserDiameter`；多指取 `EraserDiameter` 与包络直径加 `PalmExtra` 的较大者，限制在 `EraserParameters.DiameterMin` 与 `DiameterMax` 之间；包络接触半径只取触点宽度的一半，不考虑触点高度；组内含手掌触点时改用掌擦直径规则。手指触点签名变化时在新中心重建命中测试器。
- 任一擦除组的逻辑直径变化超过 `RebuildThreshold` 时重建命中测试器。
- 同一擦除组用过手掌后，手掌抬起即结束该组擦除周期，组内剩余手指不续擦；其他独立擦除组不受影响。无手掌接触的多指擦抬指后继续擦除，剩单指时直径回到 `EraserDiameter`。
- 设备不上报有效尺寸或尺寸不在 20 ~ 2000 视口 DIP 内时没有手掌触点，行为与按触点数量触发多指擦一致。

### 边缘滚动提示

视口四边各有一条热区，宽度取构造期选项中对应侧的 `EdgeScroll*Threshold`。热区内有笔画包围盒且该方向还能平移时，该侧应有提示。控件只提供状态与动作，提示元素由宿主绘制：

- `IsEdgeHintVisible(EdgeScrollSide)` 返回该侧当前是否应显示。
- `EdgeHintsChanged` 在四侧状态变化时触发，宿主据此刷新提示元素。
- `ScrollEdgeClear(EdgeScrollSide)` 平移画布直到该侧热区内没有笔画，过渡 0.18 秒。

细节：

- 每侧阈值为 0 时该侧关闭；四侧阈值均为 0 时该功能关闭，四侧均返回 `false`。
- 触摸按下、鼠标按下、滚轮与替换 `Strokes` 都会中断过渡。
- 有会话在途时 `Top` 与 `Left` 的 `ScrollEdgeClear` 直接返回，避免左/上扩展改动坐标系。
- 四侧余量不足时先扩展画布；左/上扩展会平移内容并抬高偏移。
- 判定与平移量按笔画包围盒计算，边界相接不算命中；目标多走 1 视口 DIP，避免相切时的浮点误差把提示留在原地。

### 使用注意

- 手势阈值、四侧热区、历史容量与滚轮行为只在构造时读取；`PalmEraseFingers`、手掌阈值与橡皮参数同理。改动需重建画布。
- `Strokes` 赋值是替换集合：清空选区、盖章状态、激光轨迹与撤销历史，结束在途手势，并把画布扩展到容纳全部笔画；赋 `null` 时为空集合；替换后发 `StrokesReplaced`。
- `OffsetX` / `OffsetY` 的写入立即反映到屏幕与读取值，只把视口放到画布内、不留余量；一次设置整幅视图并补足余量用 `CurrentView`。
- 视口变换会话激活后独占输入：其余非掌擦会话结束，掌擦会话保持；后续触点在并拢时并入该会话，其余触点忽略。
- 视口变换与多指擦在相关手指近乎同时落下时激活：按下时刻跨度不超过 `SimultaneousTouchWindow` 毫秒，且各手指相对按下位置的最大位移不超过 `SimultaneousTouchMoveTolerance` 视口 DIP；逐个落下的手指按当前 `DrawingAttributesNext` 工具处理。
- 多指近乎同时落下且未达到 `PalmEraseFingers`、开启视口变换、当前工具非图章非选区、触点非手掌、线擦与形状除外时，按位置分组归属会话：前 `SimultaneousTouchGroupIgnorePositionMaxFingers` 指忽略位置并入第 1 指所在组，其余指与阈值 `SimultaneousTouchGroupDistance` 内最近触点同组或新建组；不合并、不拆分已有组。只读时不分组；达到 `PalmEraseFingers` 的批次由掌擦批次路径处理。
- `WheelAction` 为 `Scroll` 时普通滚轮纵向滚动，一格为 `ScrollStep` 乘当前缩放；`Ctrl` + 滚轮缩放，`Alt` + 滚轮横滚。`Zoom` 时普通滚轮缩放，`None` 时忽略全部滚轮（含修饰键）。
- `IsReadOnly` 只挡输入：触摸不进入形状、图章、选择、橡皮与擦除分支，只建立只读导航会话；单指与手掌保持待定，并拢多指进入视口变换平移缩放；鼠标与手写笔不建立合成触点；`Undo` 等公共方法仍可调用。
- 形状工具每根手指独立绘制一条形状，多指并拢不转视口变换；图章工具多指轻击不移动时每根手指各落一章，多指位移超过 `SimultaneousTouchMoveTolerance` 后清除全部图章资格，并拢且按下时刻在窗口内时转视口变换。
- 选区手势：选框始终是轴平行矩形，旋转不会让框本身转动；平移与分轴缩放用段起始包围盒推算，旋转时按笔画重新计算。手柄取最近命中，拖过锚点即镜像翻转，锚点两侧 `FlipHysteresis` 内保持方向；缩放起手吃掉 `SelectionMoveThreshold` 的抖动，拖动同样要越过该位移；旋转在手柄入口按 `RotateSnapStep` 吸附，`RotateSnapTolerance` 内生效。
- `UseDefaultCommands` 只决定控件是否接管键盘；命令的可用性由画布状态决定，与它无关。宿主在窗口上注册 `InputBindings` 并把 `CommandTarget` 指向画布时，键盘不依赖画布焦点。
- 擦除手势按会话批次记撤销：一个橡皮组的一次手势记一步，不同橡皮组各自成项；手势中的清空、粘贴等画布改动各自成为独立撤销项，次序与调用先后一致。
- `Esc` 绑定的 `Cancel` 在有选区时先清空选区，随后取消在途手势与盖章；只清选区用 `Deselect`。
- `Paste(Point)` 按剪贴板内容的包围盒左上角定位，`StampPasteAt(Point)` 按包围盒中心定位；命令 `Paste` 以视口中心为中心落章。
- 删除路径统一经过 `StrokeErasing`：`DeleteSelected`、`CutSelected`、面积擦、单指笔画擦与替换擦除结果都可取消；取消的笔画保留，选区按剩余笔画更新；`CutSelected` 在删除被取消时只完成复制；撤销与重做直接改集合，不经过该事件。

### 与 `InkCanvas` 的差异

以下能力不提供或名称不同，宿主需要时另行实现：

- 元素子层：`Children`、`Top` / `Left` / `Right` / `Bottom` 附加属性、元素选择与元素变换
- `ApplicationGesture` 识别与 `GestureOnly`、`InkAndGesture` 两种模式
- 文本与 XAML 剪贴板格式；剪贴板只支持 `InkSerializedFormat`
- 干墨由内层 `InkPresenter` 显示，`StrokeVisual` 自绘湿墨；笔锋由 `TaperParameters` 配置；输入统一由触摸状态机处理
- 从 `InkCanvasNext` 派生并覆写笔画收集、擦除或选区行为
- 同名 `EditingMode` 属性；当前工具用 `DrawingAttributes.Mode`，反转笔用 `InvertedMode`
- `HitTestSelection` 返回 `SelectionHitResult`，比 `InkCanvasSelectionHitResult` 多 `Rotate`

## 适用于

| 产品 | 版本 |
| --- | --- |
| Windows Desktop | .NET 11 及更高版本 |
| 操作系统 | Windows 7 SP1 及更高版本 |
