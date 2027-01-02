# InkCanvasNext 内部架构

> 范围：`LightBoard/InkCanvasNext` 控件内部架构；宿主窗口、工具栏、页面与导出不在范围内。
> 说明：输入、协作与会话、行为与输出、视图、渲染、历史与调试模块的职责和现有约束。

## 1. 总览

`InkCanvasNext` 是 WPF 墨迹画布控件，内部由三层组成：

1. **输入层**：Mouse、Stylus、Touch 统一成 `TouchContact` 事实与 `InputArbiter` 仲裁；可写模式下 Mouse 与 Stylus 经 `SyntheticTouchDevice` 进入触摸事件通道。
2. **协作与会话层**：`Coordination` 决定触点分组，`SessionManager` 保存会话与指针归属，`SessionArbiter` 驱动准入、迁移与行为规则。
3. **行为与输出层**：`Primary`、`Erase`、`ViewTransform`、`SelectionTransform` 更新状态，输出到 `Strokes`、`VisualCanvas`、视口、选区覆盖层与历史记录。

当前 `InkHost` 为 `InkPresenter`，Child 为自绘湿墨层 `multiTouchCanvas`；输入只经触摸事件流程处理，主操作笔画由 `StrokeVisual` 自绘并提交到 `InkHost.Strokes` 显示干墨。

```text
Preview 输入
  ├─ Mouse  ─┐
  ├─ Stylus ─┼─ InputArbiter（Touch > Mouse > Stylus）
  └─ Touch  ─┘
        │
        ├─ SyntheticTouchDevice（MousePointer / PenPointer）
        └─ 真实 Touch
              └─ touches / touchStarts（TouchContact 事实表）
                    ├─ ShouldTreatAsPalm（真实 Touch 分类）
                    └─ AdmitPointer（只读 / 线擦与形状逐指 / 落指批次 / 橡皮圆 / 图章）
                          └─ InputSession（SessionManager 管理，Tool 创建时冻结）
                                ├─ UpdateSessions / ResolveTick（SessionEvent → EdgeId）
                                └─ TransitionPlan → ApplyEdge（ExitSlots / EnterSlots）
                                      ├─ Primary（StrokeVisual / 形状 / 图章 / 激光）
                                      ├─ Erase（每会话 Eraser）
                                      ├─ ViewTransform（平移与缩放）
                                      └─ SelectionTransform（选区）
```

## 2. 目录与文件职责

| 文件 | 职责 |
| --- | --- |
| `InkCanvasNext.xaml` / `.xaml.cs` | 外层视觉树、`InkHost` 创建与事件订阅、工具属性应用、文档背景页 |
| `InkCanvasNext.Properties.cs` | 依赖属性、公开属性与公开事件声明 |
| `Core/Session/Session.cs` | `BehaviorKind`、`SessionPhase`、`EraseSource`、`ViewLockKind`、`ResourceClaim`、`SessionState`、`SessionPosition`、`InputSession` 与各行为状态 |
| `Core/Session/SessionManager.cs` | 会话集合、指针归属 `owners`、`ViewOwner` / `SelectionOwner` 独占槽、`AttachPointer` / `DetachPointer`、`HasArmedStampSession`、`Snapshot` |
| `Core/Session/SessionArbiter.cs` | `Snapshot`、`UpdateSessions`、`AppendSessionEdge`、`UpdateSession`、`FlushCurrent`、`DispatchMove`、`OnExternalViewChanged` |
| `Core/Session/SessionArbiter.Admission.cs` | `AdmitPointer`、`AdmitReadOnly`、`AcceptsSession`、落指批次、`StartTask` / `TaskEdge`、`RoutePointerDown` |
| `Core/Session/SessionArbiter.Grouping.cs` | `TryAdmitLandingGroup`：落指批次位置分组的准入分支 |
| `Core/Session/SessionArbiter.Rules.cs` | `SessionEvent` 与纯函数 `ResolveTick`（只读导航、图章轻击、掌擦、视口变换与选区规则） |
| `Core/Session/SessionEdges.cs` | `EdgeId`、`EdgeEvent`、`EdgeDef` 与 `EdgeTable.Find` |
| `Core/Session/SessionPlan.cs` | `PlanStep` 与 `TransitionPlan` |
| `Core/Session/SessionArbiter.Transitions.cs` | `CreateSession`、`CommitPlan`、`ApplyEdge`、`EnterSession`、`ExitSession`、`TransitionSession`、`AllocateSlots` |
| `Core/Session/SessionArbiter.Actions.cs` | `ExitSlots`、`EnterSlots`、`EnterViewSlot`、`JoinPrimaryPointer` |
| `Core/Session/Coordination.cs` | `CoordinationMode`、`CoordinationGroup`、`IsWithinCluster`、`EnterCollaboration`、`ResetCoordination` |
| `Core/Session/Traits.cs` | 纯工具快照 `ToolSnapshot` 与 `SessionTraits` |
| `Input/Touches.cs` / `TouchContacts.cs` | 触点结构（含落指批次标志）、集合纯函数：计数、首指、主触点、最大距离、捏合、包络圆、质心与按下时间窗口 |
| `Input/TouchGrouping.cs` | `TouchGrouping`：落指批次收集与位置分组目标求值，算法可替换 |
| `Core/EditingMode.cs` | `PenInverted`、`ActiveEditingMode`、`ActiveEditingModeChanged` |
| `Core/Options/DrawingAttributesNext.cs` | 工具配置记录与归一化、当前笔触属性 `PenAttributes` 同步 |
| `Core/DebugSnapshot.cs` | 全部会话、触点归属、输入、工具、视图与状态的调试快照 |
| `Core/Options/Options*.cs` / `Parameters.cs` / `EraserParameters.cs` / `PenParameters.cs` / `DrawingAttributesExtension.cs` | 构造期选项、阈值与参数 |
| `Core/Modes.cs` | `InkCanvasNextMode`、`ShapeKind`、`StampAction`、`SelectionDragMode`、`MouseWheelAction` 公开枚举 |
| `Core/Geometry2D.cs` | 距离、中点、角度与矩阵判断纯函数 `Geometry2D` |
| `Core/RingBuffer.cs` | 历史环形缓冲 |
| `Input/InputArbiter.cs` | 输入优先级与设备分类 |
| `Input/Devices.cs` / `Devices.Tracking.cs` | 触摸 Preview 事件、触点事实表、捕获、上下移动跟踪、设备移除 |
| `Input/SyntheticTouch.cs` | `SyntheticTouchDevice`：把 Mouse / Pen 上报成触摸事件 |
| `Input/Mouse.cs` | 鼠标 Preview 事件、滚轮、合成鼠标触点、鼠标捕获、图章目标查询与按冻结工具执行的 `TryStamp` |
| `Input/Pen.cs` | 手写笔 Preview 事件、`UsesPenTouch`、合成笔触点、中间采样点搬运 |
| `Input/PenBarrel.cs` | 笔杆按钮状态与 `BeginBarrelErase` |
| `Input/DevicePressure.cs` | 手写笔设备压力映射纯函数 `Map` |
| `Input/TouchSamples.cs` | 触摸事件采样点展开与连续重复坐标过滤 |
| `Input/PenCursor.cs` / `PenCursorHost.cs` | 笔悬浮光标、多线擦圆环绘制与窗口挂接 |
| `Behaviors/Primary/MultiTouch.cs` | `StrokeVisual` 自绘管线、主操作输出启动、`AppendTouchPoints`、`EndPrimaryPointer` |
| `Behaviors/Primary/Shapes.cs` | 形状草稿、按草稿归属的预览与提交 |
| `Behaviors/Primary/LaserPen.cs` / `LaserStroke.cs` | 按指针保存激光轨迹、寿命计时与视觉 |
| `Behaviors/Erase/Eraser.cs` | 单个 `Eraser`：增量命中测试器、反馈圆、标签、记录标记、`Update` / `Rebase` / `End` / `Detach` |
| `Behaviors/Erase/Eraser.Session.cs` | 每会话橡皮分配与释放、`UpdateErasersCore` / `UpdateAreaEraser`、多指与掌擦几何、`EndEraserCycle` |
| `Behaviors/Erase/Eraser.Groups.cs` | 掌擦组计划、进入 `Erase` 时的多触点拆分与拆分边创建 |
| `Behaviors/Erase/Eraser.Circle.cs` | 橡皮圆求值、圆距离加入判定与面积擦目标查询 |
| `Behaviors/Erase/Eraser.Landing.cs` | 同时落多指识别、触点批次标志驱动的迁出与新橡皮重叠许可 |
| `Behaviors/Erase/LineEraseMarks.cs` | 线擦共享笔画标记表与引用移出接口 |
| `Behaviors/Erase/StrokeErase.cs` / `StrokeEraser.cs` | 线擦资格、轨迹命中、抬手提交与标记表接入 |
| `Behaviors/Erase/PalmErase.cs` / `PalmErase.Geometry.cs` / `PalmErase.Debug.cs` | 手掌分类、碎片转手掌、手掌簇、包络与面积直径、接管判定、调试快照 |
| `Behaviors/Erase/StrokeErasing.cs` | `StrokeErasing` 事件与统一删除入口 |
| `Behaviors/ViewTransform/Gestures.cs` | 视口平移缩放基线、缩放锁、`Smooth` 映射、视口写入 |
| `Behaviors/ViewTransform/OneEuroFilter.cs` | 指距 One Euro 滤波状态与步进计算 |
| `Behaviors/ViewTransform/ZoomSmoothing.cs` | 指距比软死区映射 |
| `Behaviors/Selection/*` | 选区控制器、输入、变换、双指、套索、矩形、手柄、事件、提交、视觉、查询与命令 |
| `View/View.cs` / `ViewState.cs` | `View` 值类型、`CurrentView` 写入、`ApplyView`、`EnsureCanvasFill`、视口变化帧合并 |
| `View/CanvasGrowth.cs` | 画布四边扩展、内容平移、`ShiftContent`、`pendingShift` |
| `View/EdgeScroll.cs` / `EdgeHint.cs` | 四侧热区、边缘提示状态与边缘滚动动画 |
| `Rendering/StrokeVisual.cs` | 自绘活动笔画 `StrokeVisual` 与 `VisualCanvas` 图层容器 |
| `Rendering/Taper.cs` | 笔锋参数与湿墨/干墨分段压力改写 `Apply`、`Effective`、点集复制 |
| `Rendering/Export/StrokeExport.cs` / `PreviewResult.cs` | 位图导出、PNG 导出、页面缩略图与预览结果 |
| `History/UndoRedo.cs` | 变化归并、撤销重做栈、`StrokesChanged` 监听、`HistorySnapshot` |
| `History/UndoRedo.Erase.cs` | 每会话擦除累积批次、封口入栈与掌擦组批次拼接 |
| `History/UndoRedo.Attribute.cs` | 选区属性变更记录 `AttributeChanges` |
| `Strokes.cs` | 笔画集合公开操作、剪贴板、图章写入、选区构建 |
| `StrokeClipboard.cs` / `StrokeCollectionPlacement.cs` | 重复笔画读写与笔画集合定位 |
| `Operations.cs` | `InkCanvasOperation`、`InkCanvasOperationEventArgs`、`OperationCompleted` |
| `Commands/Commands.cs` | 默认命令、键位、焦点与执行逻辑 |
| `Automation.cs` / `Extensibility.cs` | 自动化 Peer 与新笔画点集描述 |
| `DebugVisual`（宿主侧） | 读取 `DebugSnapshot` 显示调试浮层 |

## 3. 输入层

### 3.1 输入种类与仲裁

`InputArbiter` 维护：

- 优先级：`Touch` > `Mouse` > `Stylus`；
- `touchIds` 集合与 `touchCount`，`mouseDown` / `mouseAccepted`，`penDown` / `penAccepted`；
- `StrokeKind`：最近被接受的输入种类；
- `KindOf(StylusDevice?)`：设备类型 `Touch` 判为 `Touch`，设备号 0 或平板号 0 判为 `Mouse`，其余为 `Stylus`。

被拒绝的输入仍记录按下，直到对应抬起才结束。

### 3.2 合成触点

`SyntheticTouchDevice` 继承 `TouchDevice`：

- 固定编号 `MouseId = int.MaxValue - 1`、`PenId = int.MaxValue - 2`；
- `GetTouchPoint` 按控件布局变换把存储位置换算到目标元素，尺寸固定返回 `1 × 1`；
- `Down` / `Move` 写入位置、压力与是否有设备压力，再上报对应触摸事件；`Down` 调用 `Capture(owner.InkHost)`；
- `Up` 上报抬起，`Up` 后调用 `Release`；`Reset` 用于窗口失活或捕获丢失后的复位并清压力状态；
- `1 × 1` 尺寸落在 `IsUsableContactSize` 范围之外，合成触点不会进入手掌分类。

### 3.3 触点事实与手掌分类

`TouchContact` 保存：

- `Device`：`TouchDevice`；
- `Position`：控件根可视坐标；
- `Size`：`TouchPoint.Size`，视口 DIP；
- `Kind`：`TouchKind.Finger` 或 `TouchKind.Palm`；
- `JoinedAreaEraser`：单指经橡皮圆加入旧面积擦会话；
- `InLandingBatch`：属于同时落指批次。

`touches` 为 `OrderedDictionary<int, TouchContact>`，按按下顺序保存全部在屏触点；`touchStarts` 保存非手掌触点的按下位置。`TouchDevice.Deactivated` 事件由 `SubscribeDeactivated` 登记，设备停用时转 `RemoveDevice`。

手掌分类在真实触摸按下时由 `ShouldTreatAsPalm` 判断：

- 画布 `IsReadOnly` 为真或 `IsUsableContactSize` 不通过时返回 `false`；
- 尺寸有效范围为宽高均在 `20 ~ 2000` 视口 DIP 之间；
- `IsPalmSize` 要求长边大于 `PalmMinWidth` 且短边大于 `PalmMinHeight`；
- 与已有手掌触点的距离不超过 `PalmClusterDistance` 时也判为手掌；
- 其余情况走 `TryClusterToPalm`：收集距离不超过 `PalmClusterDistance` 的有效尺寸手指触点，若这些触点与当前触点的面积和大于 `PalmMinWidth × PalmMinHeight`，把这些已有触点改成 `TouchKind.Palm` 并刷新视口与选区手势基线。

`MarkTouchAsPalm` 取消该指针的多指笔画输出、更新 `touches` 与会话内 `Contacts`、移除 `touchStarts`；若它是 `SelectionDriverId`，清空驱动指并重建选区驱动。分类结果在按下时写入 `TouchKind`，移动时只更新位置与尺寸。

### 3.4 触摸事件流程

**`CanvasPreviewTouchDown`**：

1. `CancelEdgeScroll`、`HidePenCursor`；
2. 读取 `e.GetTouchPoint(this)`；
3. `FlushSelectionFrame` 结算选区合并帧；
4. 对真实 Touch 调用 `ShouldTreatAsPalm` 算出 `isPalm`；
5. 真实 Touch：`arbiter.TouchCount == 0` 时，若 `isPalm` 先 `FlushCurrent`，随后 `CancelLower(InputKind.Touch)`；调用 `arbiter.Begin(InputKind.Touch, id)`；
6. `TrackTouchDown` 写入 `touches`（含 `DownPosition`、`DownTick`）与 `touchStarts`，`SubscribeDeactivated`；
7. 取内容坐标交给 `AdmitPointer`；
8. `UpdateSessions` 求规则边并提交计划；
9. `FormPalmEraseGroups` 执行落指批次分配（掌擦组或整批转视口平移）；
10. `RoutePointerDown` 完成捕获、Pending 形状或激光启动、Active 主操作指针加入，`Pending` 墨迹记录按下采样点；
11. `UpdateErasers`。

**`CanvasPreviewTouchMove`**：

1. 更新 `touches[id]` 的位置、尺寸与最大位移平方 `MaxMove2`，并同步所属会话 `UpdateContact`；
2. 手掌触点：直接 `UpdateSessions`、`e.Handled = true`、`UpdateErasers`，不进入行为移动分发；
3. 其他触点：`DispatchMove(owner, e)`；`Pending` 墨迹在 `UpdateSession` 前把本次报文采样点追加到指针采样列表；`owner.HandlesEvent` 为真时设置 `e.Handled`；最后 `UpdateErasers`。

**`CanvasPreviewTouchUp`**：

1. `FlushSelectionFrame`；
2. 读取所属 `owner`、`wasHandled = owner is not null && owner.HandlesEvent`、`isPalm`；
3. 非手掌且 `owner` 为 `Primary`：
   - 形状属于当前指针：更新终点并 `CommitShape(session)`；
   - 当前指针 `StampArmed` 且 `TryStamp(owner.Tool, position)` 成功：清除该指针武装并在抬手位置写入克隆或粘贴图章；
   - 激光仍有当前轨迹：按会话冻结工具决定 `Laser.End(id, position)` 或 `Laser.End(id)`；
   - 自绘笔画仍有指针输出：`AppendTouchPoints`，抬起点压力沿用设备当前压力；
   - `EndPrimaryPointer` 结束该指针笔画；
4. `RemoveDevice`：合成设备回调结束仲裁，真实设备结束触摸仲裁；`TrackTouchUp` 从 `touches`、`touchStarts`、会话 `Pointers` 移除，必要时重建视口或选区基线；
5. `UpdateErasers`。

**其他结束路径**：

- `CanvasLostTouchCapture`：非 `releasingCaptures` 时移除设备、重置合成指针并刷新橡皮；
- `CanvasTouchLeave`：未捕获到 `InkHost` 时移除设备并刷新橡皮；
- `ResetTouchState`：清合并帧、释放全部设备捕获与订阅、重置各会话掌擦状态、依次把全部会话迁移到空、清空触点与会话表、重置协作、合成指针、笔光标、输入仲裁、笔捕获、选区手势、形状与边缘滚动。

### 3.5 鼠标与手写笔

**鼠标**（`Input/Mouse.cs`）：

- `CanvasPreviewMouseDown`：复位边缘滚动与笔光标；`UseDefaultCommands` 为真时聚焦；由笔提升的鼠标事件跳过；其余调用 `BeginMouseContact`；
- `BeginMouseContact`：仲裁拒绝时只记录按下；接受后取消低优先级输入、`arbiter.Begin(Mouse)`；只读直接返回；存在会话或在屏触点时拦截鼠标事件；否则 `MousePointer.Down(position)`；左键按下且 `InkHost.CaptureMouse()` 成功时记录 `mouseCaptured`；`CanvasLostMouseCapture` 仅在 `mouseCaptured` 为真时清理会话；
- `CanvasPreviewMouseMove` / `Up`：指针仍按下时转发 `MousePointer.Move`/`Up`，抬起后结束鼠标仲裁并释放鼠标捕获；
- 滚轮：按 `WheelAction` 与修饰键换算为缩放、横向滚动或纵向滚动；
- `HasStampTarget(ToolSnapshot)` / `TryStamp(ToolSnapshot, Point)`：读取传入工具快照；克隆要求有选区，粘贴要求剪贴板含墨迹且返回 `StampPasteAt` 结果；触摸与鼠标路径传会话冻结工具。

**手写笔**（`Input/Pen.cs`、`PenBarrel.cs`、`DevicePressure.cs`）：

- `CanvasPreviewStylusDown`：`KindOf` 判为 `Touch` 时维护触摸仲裁计数；判为 `Mouse` 时转 `BeginMouseContact`；判为 `Stylus` 时先检查 `Accepts(Stylus)`，有触摸按下则 `ResetTouchState`，再读设备压力并 `BeginPenContact`；
- `BeginPenContact`：记录 `PenInverted`；`BeginBarrelErase` 成立时返回 `false`；`UsesPenTouch(inverted)` 为真时捕获 Stylus，`PenPointer.Down(position, pressure, usesDevicePressure)`；
- `UsesPenTouch`：只读返回 `false`；`Laser` 或 `EraseArea` 返回 `true`；反转笔仅在 `InvertedMode == EraseArea` 时返回 `true`；普通笔返回 `true`；
- 压力可用性：`UsesDevicePressure(device)` 要求 `Pen.UseDevicePressure` 开启且 `device.TabletDevice.TabletHardwareCapabilities` 含 `SupportsPressure`；不可用时压力固定为 `DefaultPressure = 0.5`；
- 压力换算：`DevicePressure.Map(pressure, useDevicePressure)` 将设备压力反解为 WPF 压力 `(p - 0.25) / 1.5`，限制到 `[0, 1]`；关闭设备压力时返回 `0.5`；
- 移动：`PenPointer.MoveFrom(e)` 对笔报文的每个采样点换算压力并依次更新合成触点；`PenPointer` 或 `MousePointer` 按下时转发；
- 抬起：合成指针 `Up`，保留最后一个采样点压力；结束笔仲裁、`EndPenContact` 清反转状态、释放笔捕获；
- 压力与湿墨：存在可用设备压力时以设备压力为最高优先级，湿墨与干墨均不叠加尾部渐细；无可用设备压力时压力取默认值，按 `Taper.Enabled` 与 `Taper.Wet` 决定湿墨尾部渐细，落笔后保留 `Taper.Enabled` 的笔锋。

## 4. 会话模型

### 4.1 `SessionPosition`

`SessionState` 为名义状态：`None`、`PrimaryPending`、`PrimaryActive`、`LineErasePending`、`LineEraseActive`、`AreaErasePending`、`AreaEraseActive`、`ErasePalmActive`、`View`、`Selection`。

`SessionPosition` 是只读记录结构，经构造函数 `SessionPosition(SessionState state)` 直接建立；默认值表示 `None`。派生投影：

- `Kind`：`Primary`、`Erase`、`ViewTransform`、`SelectionTransform`；
- `Phase`：三个待定状态取 `Pending`，其余取 `Active`；
- `Source`：线擦与面积擦为 `Tool`，掌擦为 `Palm`，其余为空；
- `IsLineErase`、`IsAreaErase`、`IsToolErase`、`IsPalmErase`、`IsPending`；
- `AreaEraseHost`：`Primary` 或面积擦；
- `Claim`：`Primary`、`Erase` 取 `InkWrite`；`View` 取 `View`；`Selection` 取 `Selection`。

### 4.2 `InputSession`

`InputSession` 保存一个触点组及其行为状态：

| 成员 | 说明 |
| --- | --- |
| `Position` | 当前 `SessionPosition` |
| `Tool` | 创建时冻结的 `ToolSnapshot` |
| `ReadOnly` | 只读触摸建立的导航会话标记 |
| `Kind` / `Phase` | `Position` 的派生读取 |
| `Contacts` | 本会话触点，按按下顺序保存在 `OrderedDictionary<int, TouchContact>` |
| `Pointers` | 本会话指针输出 `SessionPointer` |
| `Primary` | `PrimaryState?`：`CustomPipeline`、`Shape` |
| `Erase` | `EraseState?` |
| `View` | `ViewTransformState?` |
| `Eraser` / `StrokeEraser` | 本会话独占的擦除器 |
| 派生属性 | `Traits`、`BlocksNativeInput`、`OverridesEditing`、`AreaEraseHost`、`HasPrimaryVisual`、`HandlesEvent`、`HasArmedStamp` |
| 方法 | `AddPointer`、`UpdateContact`、`RemovePointer`、`ContainsPointer`、`TryGetPointer`、`SnapshotPointerIds`、`ArmStamp`、`ClearStampArmed`、`UsesEraserCycle(static)`、`BeginPalmEraseLifetime`、`ResetPalmEraseLifetime`、`ResetPalmState` |

关联类型：

- `SessionPointer`：`Primary` 输出 `PrimaryPointer?`、`PrimarySamples`、`UsesDevicePressure`、`StampArmed`；
- `PrimaryState`：`CustomPipeline`、`ShapeDraft? Shape`；
- `PrimaryPointer`：`StrokeVisual? Stroke`；
- `ShapeDraft`：`PointerId`、`Start`、`End`、`Kind`；
- `EraseState`：`PalmCluster`、`AreaEraseUsed`、`AreaEraseCycle`、`AreaClusterSignature`、`FingerClusterSignature`、`AreaCycleStart`、`FrozenPalmDiameter`、`AllowOverlap`，以及 `BeginAreaEraseCycle` / `EndAreaEraseCycle`；
- `ViewTransformState`：`PanPoint0`、`PanZoomAnchor`、`InitialScale`、`PinchDistance0`、`PanDisplacement`、`LockKind`，`Reset` 还原初值。

会话元数据：

- `BlocksNativeInput`：`View`、`Selection`、`PrimaryActive` 且 `CustomPipeline` 为真；
- `OverridesEditing`：`View`、`PrimaryActive` 且 `CustomPipeline` 为真、`ErasePalmActive`；
- `InputSession.UsesEraserCycle(session)`：`IsPalmErase` 或 `IsAreaErase`；
- `HandlesEvent`：`BlocksNativeInput`、`UsesEraserCycle`，或非只读会话的图章主操作；
- `ToolSnapshot` 只含 `Mode`、`ShapeKind`、`Stamp` 及派生谓词；`IsStamp` 不依赖模式，`IsSelectionEntry` 要求 `Select` 且非图章，`AllowsMultiDraw` 要求非图章且模式为 `Ink`、`Select` 或 `Laser`。

### 4.3 `SessionManager`

`SessionManager` 保存：

- `sessions`：按加入顺序保存 `InputSession`，对外暴露 `All`、`Count`、`Snapshot()`、`Contains()`；
- `owners`：`Dictionary<int, InputSession>` 指针归属表，`Owner(id)` 查询；
- `ViewOwner` / `SelectionOwner`：两个独占槽位；
- `AttachPointer(session, id, contact)`：同时写入 `session.Contacts/Pointers` 与 `owners[id]`；
- `DetachPointer(session, id)`：从会话与归属表同时移除；
- `Add` / `Remove`：加入或移除会话，维护槽位与归属索引；
- `UpdatePosition(session, previous, current)`：位置占用资源变化时释放旧槽、占用新槽；
- `HasExclusiveConflict(requesting, target)`：按目标 `Claim` 检查 `ViewOwner` / `SelectionOwner` 是否被其他会话占用；
- `HasArmedStampSession`：遍历会话的 `HasArmedStamp`。

### 4.4 `Coordination`

`CoordinationMode` 取 `Independent` 或 `Collaborative`：

- `Independent`：每个指针可以独立开启任务；唯一既有会话与新触点距离在 `TouchSpacingThreshold` 内时进入协作态；
- `Collaborative`：`CoordinationGroup` 指向唯一共享触点组；
- `IsWithinCluster(session, contact)`：触点与组内任一触点距离不超过 `TouchSpacingThreshold` 时为真；
- `ResetCoordination`：回到 `Independent` 并清空 `CoordinationGroup`；
- `EnterCollaboration` / `ReleaseCoordinationGroup` 修改协作态与协作组引用。

## 5. 准入、规则与迁移

### 5.1 准入

`AdmitPointer(id, canvasPos)` 读取当前工具快照后，分支顺序如下：

1. 读取 `touches[id]`，不存在返回空；
2. `ViewOwner` 存在：`AcceptsSession(viewOwner, contact)` 为真则并入，否则丢弃；
3. 画布 `IsReadOnly` 为真：进入 `AdmitReadOnly`；
4. 线擦或形状工具且触点非手掌：`StartTask` 新建独立会话，每根手指各自持有 `PrimaryPending` 或 `LineErasePending`；
5. `TryAdmitSimultaneousLanding` 命中落指批次：读触点 `InLandingBatch` / `JoinedAreaEraser` 标志，按橡皮工具迁出、新建或加入可重叠会话，否则转换成独立任务；
6. `FindAreaEraserTarget` 命中面积擦会话：按到橡皮圆距离小于 `max(EraserJoinDistance, 候选半径)` 取最近者，手指记录 `JoinedAreaEraser` 后并入；
7. 关闭视口变换时的非手掌、非选择工具手指：`StartTask`；
8. `IsStampStart`：非手掌、图章工具、无已武装指针且存在目标时 `StartTask`；
9. `TryAdmitLandingGroup`：开启视口变换、非图章、非选区、非手掌且当前批次手指数在 2 到 `PalmEraseFingers` - 1 之间时按位置分组加入同组会话，否则新建；批次触点由 `TouchGrouping.CollectBatch` 收集，目标组由 `TouchGrouping.ResolveTarget` 求值；
10. `Coordination == Independent`：当前唯一会话可接受且无需拆任务时进入协作并加入，其余 `StartTask`；
11. `CoordinationGroup` 存在：需要拆任务则 `StartTask`；不能接受时面积擦与掌擦会话 `StartTask`，其余丢弃；
12. 其余：`StartTask`。

`AdmitReadOnly(id, contact, tool)`：不按工具分支；满足单会话或协作组接受且不拆任务时并入，否则建立 `ReadOnly = true` 的 `PrimaryPending` 会话。只读触摸不会进入形状、图章、选择、橡皮或擦除分支。

`AcceptsSession(session, contact)` 按 `SessionState` 查表：

- `View`：触点间距内；
- `AreaErasePending`：手掌按触点间距；手指要求同批且触点间距内；
- `PrimaryPending`、`PrimaryActive`：手指恒接受；手掌要求触点间距内；
- `Selection`：触点间距内；
- 其余状态不接受。

`ShouldStartSeparateTask(session, contact)`：非手掌、会话为 `PrimaryPending` 且 `IsNearSimultaneous(session, contact)` 为假时为真。

`StartTask` 与 `TaskEdge`：

- 手掌：选择工具且按下位置在选区内时返回空；否则按 `CreatePalmErase` 建立掌擦会话，协作态写入 `CoordinationGroup`；
- 手指：`Select` 且非图章按 `CreateSelection`；线擦按 `CreateLineErasePending`；面积擦在已有会话时按 `CreateAreaEraseActive`，否则 `CreateAreaErasePending`；其余按 `CreatePrimary`；非选择会话在协作态写入 `CoordinationGroup`；
- 每个新建边经 `CreateSession` 写入冻结工具并执行进入动作。

落指末尾执行 `FormPalmEraseGroups` 批次分配：批次为按下时刻跨度在 `SimultaneousTouchWindow` 内且位移未超容差的全部手指，数量达到 `PalmEraseFingers` 且不涉及选区会话时按触点间距划分连通组。全部分散（无任何成组）时整批转视口平移（`CreateView` 边），批次已入擦除会话时并入一个掌擦会话；有成组时每组转掌擦——擦除类会话中的组整组合并，绘制与视口会话中的组按橡皮圆（`SplitCircleGroups`）拆分后逐组建掌擦会话，已有掌擦覆盖的手指并入其会话；落单手指保持现状。被并会话先 `ReleaseSessionEraser` 再退出，避免重复补发 Erase 操作。

### 5.2 规则求值

`UpdateSessions` 遍历会话快照，对仍在册的会话调用 `AppendSessionEdge`，随后一次 `CommitPlan`。`UpdateSession` 对单个会话求边并立即提交。`FlushCurrent` 提交在途输出。

`AppendSessionEdge(session)` 读取会话冻结工具与只读标记，计算：

- `d2`：手指最大两两距离平方；`l2 = TouchSpacingThreshold2`；`c2 = TouchDisplacementThreshold2`；
- `x2`：非手掌触点相对按下位置的最大位移平方；
- `simultaneous`：`IsNearSimultaneous(SimultaneousTouchWindow, SimultaneousTouchMoveTolerance2)`；
- `downTogether`（仅图章工具）：手指按下时刻落在 `SimultaneousTouchWindow` 内，不看位移；
- `movedBeyondTap`（仅图章工具）：`x2 > SimultaneousTouchMoveTolerance2`；
- `canEnterMultiDraw = tool.AllowsMultiDraw && (!MultiDrawFromDrawOnly || 当前为 PrimaryActive)`；
- `palm = !ReadOnly && fingers >= PalmEraseFingers`；
- `selectionMixed` / `selectionAllOutside`：非只读且选择工具且手指数不少于 2 时用 `ClassifyTouches` 计算；
- 图章多指且 `movedBeyondTap` 时清全部指针的 `StampArmed`。

随后以 `SessionEvent` 调 `SessionRules.ResolveTick(state, ev)` 返回 `EdgeId?`，非空则加入计划。

`ResolveTick` 分支：

- `TotalCount == 0`：`ContactExit`；
- `ReadOnly`：仅 `PrimaryPending`、`ViewTransformEnabled`、手指数不少于 2、`d2 <= l2` 且 `simultaneous` 时返回 `PrimaryEnterView`，其余停留；
- 掌擦接管（`ResolvePalm`）：`PalmCount > 0`、`EraseByPalm` 且非只读；`Selection` 要求全部在选区外；待定状态恒接管；`View`、`PrimaryActive`、线擦与面积擦激活态要求 `FingerCount == 0`；按来源状态返回对应的 `*ToPalm` 边；
- 待定状态（`ResolvePending`）：
  - 图章且手指数不少于 2：未超位移容差停留；超容差后并拢、开启视口变换且 `downTogether` 时返回 `PrimaryEnterView`，否则停留；
  - 单指移动超起笔阈值：`PrimaryDrag`、`LineEraseDrag` 或 `AreaEraseDrag`；
  - 手指数不少于 3、满足手掌条件、同批且并拢或擦除工具：返回对应的 `*PendingToPalm`；
  - 开启视口变换、手指数不少于 2、并拢且同批：返回对应的 `*EnterView`；
  - 线擦或面积擦任一触点位移超阈值：对应 `LineEraseDrag` / `AreaEraseDrag`；
  - `PrimaryPending`、手指数不少于 2、分开、可进入多指绘制：`PrimaryMultiDraw`；
  - `PrimaryPending`、开启视口变换、手指数不少于 2、分开、`MultiDrawFromDrawOnly`、工具允许且同批：`PrimaryEnterView`；
  - 其余停留；
- `PrimaryActive`、`LineEraseActive`、`AreaEraseActive`：手指数为 0 返回 `ContactExit`，其余停留；
- `Selection`：手指数为 0 返回 `ContactExit`；混合时停留；全部在选区外且满足并拢或手指路径时按条件返回 `SelectionToPalm`、`SelectionToView`；分开且可多指绘制时返回 `SelectionToMultiDraw`；其余停留；
- `View`：手指数为 0 返回 `ContactExit`；满足多指擦条件时 `ViewToPalm`，其余停留。

### 5.3 边与计划提交

边定义在 `SessionEdges.cs`：创建边（`CreatePrimary`、`CreateLineErasePending`、`CreateAreaErasePending`、`CreateAreaEraseActive`、`CreatePalmErase`、`CreateView`、`CreateSelection`、`SplitEraserGroup`），规则边（`PrimaryDrag`、`PrimaryMultiDraw`、`PrimaryEnterView`、各类 `*ToPalm`、`LineEraseDrag`、`AreaEraseDrag`、`SelectionToView`、`SelectionToMultiDraw`、`UpgradeToPalm`），退出边（`ContactExit`、`ExclusiveExit`、`ResetExit`、`ToolChanged`）。`EdgeTable.Find(id, from, to)` 按起终状态查行。

所有位置写入经 `ApplyEdge`：

- 创建：`CreateSession(session, edge, tool, to, allowOverlap)` 写入冻结工具，调 `EnterSession`：设置 `Position`、分配行为状态、`sessions.Add`、`EnterSlots`、选择创建进入协作、`GroupSessionErasers`；`allowOverlap` 写入 `EraseState.AllowOverlap`；
- 退出：`ExitSession` 记录是否末会话与覆盖状态，`ExitSlots`，`ReleaseSessionResources`，释放协作组，移除会话；末会话执行 `ApplyIdleMode`、`ApplyView(CurrentView.Shifted(ApplyPendingRebase()))`、`UpdateEdgeHints`；否则按覆盖状态恢复 `ApplyIdleMode`；
- 迁移：`TransitionSession`；目标为 `View` 时先 `EndOtherSessions` 按 `ExclusiveExit` 结束其余非掌擦会话；执行 `ExitSlots`；行为种类变化时释放旧状态与会话橡皮；`AllocateSlots` 复用或新建状态；写 `Position` 与 `sessions.UpdatePosition`；进入 `View` 调 `EnterCollaboration`；`EnterSlots`；进入激活擦除且原行为非擦除时 `GroupSessionErasers`；按覆盖状态恢复编辑模式。

工具切换经 `ApplyEditingMode` 处理：存在会话时取消全部形状；切到非擦除工具时对工具擦会话应用 `ToolChanged` 退出边；当前 `Stamp == None` 时清全部会话的图章武装；随后刷新橡皮。

`TransitionPlan` 只保存 `PlanStep(Session, Edge, To, Target)` 列表；`CommitPlan` 按顺序对仍在册会话或新建会话调用 `ApplyEdge`，结束后清空。`GroupSessionErasers` 对多触点按橡皮圆规则分组，拆分出的会话经 `CreateSession(..., SplitEraserGroup, ..., ErasePalmActive/AreaEraseActive)` 建立。

**`ExitSlots` 顺序**：

1. 离开工具擦对应 `ReleaseStrokeEraser`；
2. 离开自绘主操作提交笔画；
3. 离开选区：目标非空且当前为路径手势时复位套索；随后 `EndSelectionTouch`；
4. 离开带擦除周期的位置且目标不带周期：`EndEraserCycle`；
5. 离开掌擦：复位掌擦生命周期；
6. 目标为空：`ReleaseAll`；
7. 离开主操作且目标不是主操作：清采样、取消形状、取消或结束激光、清全部图章武装。

**`EnterSlots` 顺序**：

1. 只读会话只处理 `View` 进入（`EnterViewSlot`）；其余直接返回；
2. 创建 `PrimaryPending` 且工具为图章：`session.ArmStamp()`；
3. 目标待定且工具需要预捕获：`CaptureAll`；
4. 激活边（主操作拖拽、多指绘制、线擦拖拽、面积擦拖拽）且需要预捕获：`CaptureAll`；
5. 目标状态：
   - `Selection`：`CaptureAll`、`BeginSelectionTouch`；
   - `View`：`EnterViewSlot`（首次进入释放再捕获、清平移量、补余量；存在视图状态时 `InitGesture`）；
   - `ErasePalmActive`：启动掌擦生命周期并释放再捕获；
   - `PrimaryActive`：`PrimaryMultiDraw`、`SelectionToMultiDraw` 时进入自绘管线；激活边且工具为墨迹时也进入自绘管线。

### 5.4 主操作管线与分流

- `EnterCustomPrimaryPipeline(session, primary)`：`ReleaseAll`、`CaptureAll`、`StartPrimaryOutputs`、`primary.CustomPipeline = true`；图章工具清全部指针的 `StampArmed`。
- `JoinPrimaryPointer(session, primary, touchId, canvasPoint, usesDevicePressure)`：读取 `session.Tool`；形状或图章返回（图章清全部武装）；激光为该指针启动轨迹；不满足 `AllowsMultiDraw` 返回；未自绘时进入管线，否则为无笔画指针启动 `StartPrimaryStroke`。
- `EndMultiTouch` / `EndPrimaryPointer` / `CancelPrimaryOutput` 与 `ClearMultiTouchVisuals` 负责自绘输出生命周期。

### 5.5 多橡皮分组

`GroupSessionErasers(session)` 在进入激活擦除且会话带多个触点时按落下顺序逐个求候选圆：到已有组橡皮圆距离小于 `max(EraserJoinDistance, 候选半径)` 则并入该组，否则新建组；其余组从原会话分离后以 `SplitEraserGroup` 边建立新会话（来源为掌擦时目标为掌擦状态，否则为面积擦激活状态）。

落指后不按橡皮圆相交合并会话；新触点按圆规则并入已有会话或新建会话，同时落下的多指新橡皮可与已有橡皮重叠；够数的落指批次由 `FormPalmEraseGroups` 按距离分配掌擦会话或整批转视口平移。

## 6. 行为模块

### 6.1 Primary（主操作）

**自绘笔画**：

- `StartPrimaryStroke(session, touchId, canvasPoint, usesDevicePressure)`：读取 `session.Tool`，要求允许多指绘制且非形状、非图章、非激光；读取会话指针；用 `PenAttributes.Clone()` 创建 `StrokeVisual`；有按下阶段采样时按 `pointer.PrimarySamples` 顺序写入全部点（含压力），否则以当前点与 `DefaultPressure` 起笔；`usesDevicePressure || pointer.UsesDevicePressure` 为真时 `taper = null`，否则取 `Taper.Effective(options.Taper, attributes)`；写入 `pointer.Primary.Stroke` 并立即 `Redraw`。
- `StartPrimaryOutputs(session)`：读取 `session.Tool`；
  - 形状、图章直接返回；
  - 激光：为会话内非手掌且没有当前轨迹的指针调用 `Laser.Start`；
  - 不满足 `session.Tool.AllowsMultiDraw` 返回；
  - 其他：为每个非手掌且尚无笔画视觉的指针调用 `StartPrimaryStroke`。
- `ContinueMultiTouchStroke(session, e)`：把 `AppendTouchPoints` 写入对应 `StrokeVisual` 后 `Redraw`。
- `AppendTouchPoints(strokeVisual, e, upAtPreviousPosition)`：WPF 原生触摸（设备类型与 `TouchDevice` 同程序集）事件带报文点时只按顺序追加报文点；空报文追加当前点，空抬起且位置与上一事件相同时跳过当前点；其余设备按中间点、当前点顺序追加；当前点压力取 `PressureOf`；`StrokeVisual.Add` 丢弃与末点距离不超过 `0.01` 的连续重复坐标。
- `EndPrimaryPointer(session, touchId)`：取 `StrokeVisual.BuildStroke()`，非空时写入 `InkHost.Strokes`，随后 `Cleanup` 并清空 `pointer.Primary`。
- `CancelPrimaryOutput(session, touchId)`：清理 `StrokeVisual` 并清 `pointer.Primary`；`CancelMultiTouchStroke(touchId)` 先查 `sessions.Owner(touchId)`。
- `ClearMultiTouchVisuals`：遍历全部会话指针，清理活动笔画视觉并清空指针输出。

**形状**：

- 准入对非手掌的形状手指逐指建立独立 `PrimaryPending` 会话，不进入同批合并与协作；不存在激活形状会话的独占丢弃；
- `StartShape(session, primary, pointerId, point)` 按 `session.Tool.ShapeKind` 建立 `ShapeDraft` 并登记属于该草稿的预览图形；
- `UpdateShape(session, pointerId, point)` 按 `ShapeDraft.PointerId` 更新终点，`ShapeEnd` 在按住 Shift 时对线段/射线/直线/箭头吸附角度、矩形与正方体约束为正方形；
- `CommitShape(session)` 清除当前草稿与其预览，两点距离小于 `ShapeCommitMinDistance` 时不提交；否则用默认属性克隆、关闭 `FitToCurve` 与高亮标记，按 `ShapePaths` 与 `ShapeMarks` 生成路径（焦点、圆心、渐近线与底面圆心标记随选项附加），虚线路径经 `DashPolyline` 切分为实段后一并写入 `Stroke`；
- 预览表为 `Dictionary<ShapeDraft, List<Polyline>>`；`HideShapePreview` 移除单个草稿的图形，`CancelShape` 只清当前会话草稿与其预览，`CancelShapes` 清理全部会话草稿与全部图形；
- 多个形状会话可同时编辑与提交，提交顺序按各自手指抬起顺序。

**图章**：

- `StampAction` 为 `Clone` 或 `Paste`；`ToolSnapshot.IsStamp` 只判断 `Stamp != None`；只读触摸由只读准入处理，不进入图章；
- `StampArmed` 存放在 `SessionPointer`；`InputSession.ArmStamp` 为新会话全部指针置位，`ClearStampArmed` 清全部指针；`EnterSlots` 创建图章待定会话时武装指针；`AddPointerToSession` 在非只读、待定图章会话且所有触点未超 `SimultaneousTouchMoveTolerance2` 时武装新指针；
- `AdmitPointer` 先按落指批次与面积擦橡皮圆规则处理；无归属且 `IsStampStart`（无已武装指针且 `HasStampTarget(tool)`）时新建 `Primary(Pending)` 会话；
- 图章多指待定会话在触点位移未超过 `SimultaneousTouchMoveTolerance` 时保持 `PrimaryPending`，不进入视口变换与多指绘制；单指移动仍经 `PrimaryDrag` 进入激活并保留图章资格；
- 手指数不少于 2 且最大位移超过 `SimultaneousTouchMoveTolerance2` 时，`AppendSessionEdge` 清除全部指针武装；并拢、按下时刻落在窗口内且开启视口变换时经 `PrimaryEnterView` 进入视口变换，其余保持无武装待定；
- `CanvasPreviewTouchUp` 对该指针执行 `stampPointer.StampArmed && TryStamp(owner.Tool, position)`，成功后清除该指针武装；`TryStamp` 按冻结工具调用 `StampCloneAt` / `StampPasteAt`，克隆无选区返回 `false`，粘贴返回 `StampPasteAt` 结果；
- 离开主操作、加入激活主操作、进入自绘管线时清全部武装；`ApplyEditingMode` 在当前 `Stamp == None` 时清全部会话武装；
- 公开 API `StampCloneAt(Point)` 以选区副本包围盒中心定位；`StampPasteAt(Point)` 以剪贴板墨迹包围盒中心定位。

**激光**：

- `LaserPen` 保存 `strokes` 列表与 `current: id -> LaserStroke` 字典；
- `Start` 创建轨迹、`Append` 追加点、`End` / `CancelActive` / `EndActive` 结束轨迹；`LaserStroke` 按存活时间 `LaserLifetime` 控制显示与过期；
- `Laser` 不写入 `InkHost.Strokes`，不参与导出、缩略图、撤销与保存。

### 6.2 Erase（擦除）

**面积擦分组**：

- 每个面积擦会话在 `Eraser.Circle.cs` 中按触点求值得到视口坐标圆心与半径；准入、分组与 `UpdateAreaEraser` 使用同一求值规则；
- 加入已有会话的判据为到圆距离小于 `max(EraserJoinDistance, 候选半径)`；落指形成掌擦组时只收集当前批次的 `Primary(Pending)` 与工具擦会话，`tool.IsErase` 保留间距豁免；
- 移动与直径调整不重新分组，归属只在落指或抬指时改变。

**工具擦除**：

- 准入按冻结工具的 `IsEraseStroke` / `IsAreaErase` 分别建立 `LineErasePending` 与 `AreaErasePending` / `AreaEraseActive` 会话；线擦与面积擦是独立名义状态；
- `InputSession.UsesEraserCycle` 在位置为掌擦或面积擦时为真；线擦状态不使用自研 `Eraser` 周期；
- `IsAreaErase` 面积擦通过每会话 `Eraser` 的增量命中测试器更新笔画：命中回调 `ReplaceErasedStroke(hitStroke, e.GetPointEraseResults())`。

**线擦**：

- 资格为位置处于 `LineErasePending` 或 `LineEraseActive` 且会话只有一个手指；`AdmitPointer` 对线擦工具非手掌触点直接 `StartTask`，每个手指持有独立会话，线擦会话不接纳新触点（含手掌），多个线擦会话可同时存在，不进入协作与视口变换；
- `StrokeEraser` 按会话挂载在 `session.StrokeEraser`，以 `IncrementalStrokeHitTester` 沿触点轨迹命中整笔；命中后由共享标记表保存原始 `DrawingAttributes`，把 `Color.A` 减半的副本写回笔画，笔画留在集合中；
- 抬手提交时在同一擦除记录窗口内恢复待删笔画原始属性、删除并封口会话批次，触发一次 `OperationCompleted(Erase)`；`StrokeErasing` 可取消单笔删除；
- 离开线擦资格、切换工具、`ResetTouchState`、失活或撤销重做前释放 `StrokeEraser` 并由标记表恢复对应会话的属性；
- 多个线擦共用 `LineEraseMarks` 标记表，同一笔只写入一次半透明属性，取消删除时为仍标记该笔的会话重新写入半透明属性；
- 线擦光标由覆盖层 `lineEraserVisual` 按活动会话绘制 20 DIP 圆环，越出控件边界不绘制。

**`Eraser` 对象**：

- 字段：`DrawingVisual visual`、`IncrementalStrokeHitTester? hitTester`、`hitTesterDiameter`、`FormattedText? labelLayout`、`center`、`renderedDiameter`、`attached`；
- 状态：`Diameter`、`Session`、`Label`、`Scale`、`Active`、`Recording`、`FeedbackVisible`、`FeedbackCenter`、`FeedbackLabelVisible`；
- `Update(canvasPosition)`：置 `Recording = true`，调用 `owner.BeginEraseRecording(Session)`；未激活时 `Start`（创建 `EllipseStylusShape` 命中测试器并 `AddPoint`），已激活时 `SyncHitTester`（逻辑直径变化超过 `RebuildThreshold` 时重建）并 `Move`（`AddPoint`）；结束后 `EndEraseRecording`；
- `Rebase(canvasPosition)`：激活状态下先 `DropHitTester` 再 `CreateHitTester`，避免旧中心到新中心的线段扫过；
- `End()`：先隐藏反馈，再清 `Active` 与命中测试器；`Detach()`：隐藏并移除视觉；`Show(screenPosition)`：更新中心、可见性与渲染；
- `OnStrokeHit` 调用 `owner.ReplaceErasedStroke`；`ReplaceErasedStroke` 经过 `StrokeErasing` 事件后可整体替换笔画。

**每会话橡皮分配**：

- 控件构造时创建一个主 `Eraser` 字段，并初始化次级橡皮工厂 `CreateSecondaryEraser`；`primaryEraserOwner` 记录主 `Eraser` 当前归属会话；
- `EnsureSessionEraser(session)`：`session.Eraser` 非空直接返回；`primaryEraserOwner == null` 时 `Eraser.End()`、设置 `Scale`、`Label`、`Session = session`、`primaryEraserOwner = session`、`session.Eraser = Eraser`；否则 `session.Eraser = CreateSecondaryEraser(session)`；
- `ReleaseSessionEraser(session)`：`session.Eraser.End()`；主橡皮清 `primaryEraserOwner` 与 `Eraser.Session`；次级橡皮清 `Session` 并 `Detach`；最后 `session.Eraser = null`；
- `UpdateErasers`：会话数为 0 直接返回；单会话走 `UpdateErasersCore`；多会话按快照逐个检查仍在册的会话；
- `UpdateErasersCore`：单指笔画擦资格满足时驱动 `StrokeEraser`，否则释放笔画擦并在 `UsesEraserCycle(session)` 为真时走 `UpdateAreaEraser`，否则释放 `Eraser` 并结算周期。

**`UpdateAreaEraser` 几何分支**：

1. `!UsesEraserCycle(session)` 时 `EndEraserCycle` 后返回；
2. `EnsureSessionEraser`，拿不到 `session.Eraser` 时返回；
3. `contacts = session.Contacts`，`(fingerCount, palmCount) = CountTouches(contacts)`，`erase = session.Erase`；
4. `palmCount > 0 && erase is not null`：
   - `geometry = GetPalmGeometry(erase, contacts)`；
   - `restart = !erase.AreaEraseCycle || geometry.ClusterSignature != erase.AreaClusterSignature`；
   - `restart` 时 `erase.BeginAreaEraseCycle()` 并写 `erase.AreaClusterSignature = geometry.ClusterSignature`；
   - `sessionEraser.Diameter = ResolvePalmDiameter(erase, geometry)`；
   - `sessionEraser.Show(geometry.Center)`；
   - `restart && sessionEraser.Active` 时 `sessionEraser.Rebase(geometry.CanvasCenter)`；
   - `sessionEraser.Update(geometry.CanvasCenter)`；
   - 返回；
5. `erase is { AreaEraseUsed: true } || fingerCount == 0`：`EndEraserCycle(session)` 返回；
6. 纯手指分支：
   - `(screenCenter, radius) = GetEnvelopeCircle(contacts)`；
   - `diameter = fingerCount == 1 ? EraserDiameter : Math.Clamp(Math.Max(EraserDiameter, radius * 2 + options.Eraser.PalmExtra), DiameterMin, DiameterMax)`；
   - `canvasCenter = GetCanvasCenter(contacts, InkHost)`；
   - 设置 `sessionEraser.Diameter`、`Show(screenCenter)`；
   - `erase` 非空且触点签名变化时写 `erase.FingerClusterSignature`，激活状态下 `Rebase(canvasCenter)`；
   - `sessionEraser.Update(canvasCenter)`。

**手掌几何**：

- `BuildPalmCluster`：取 `contacts.Values` 中最后一个手掌触点为种子，加入 `erase.PalmCluster`；反复把距簇内任一成员不超过 `PalmClusterDistance` 的手掌触点加入，直到没有变化；
- `GetPalmBox(PalmCluster)`：横向按触点位置与宽度的一半、纵向只按触点位置计算轴平行并集包围盒，返回宽高，不使用触点高度；
- `diagonal = sqrt(width² + height²)`；`PalmRatio(diagonal)` 分档：`< 300` 取 `1.5`，`< 720` 取 `2.2`，`< 1000` 取 `2.85`，其余取 `3.5`；屏幕宽度超过 `PalmLargeScreenWidth`（3000 物理像素）时档位乘 `PalmLargeScreenRatio`（0.8）；
- `GetEnvelopeCircle(contacts)`：按触点顺序取最多 20 个触点，计算位置与尺寸；`Position` 取全部所选触点的位置平均为视口质心；可用尺寸（20 ~ 2000）取 `Width / 2` 为触点半径，不使用高度；不可用尺寸按半径 0；半径为质心到各触点 `Distance + 半径` 的最大值；
- `GetPalmGeometry`：`PalmCluster` 为空返回默认；用 `GetPalmBox(PalmCluster)`、`GetEnvelopeCircle(contacts)`（全部会话触点）、`TranslatePoint(center, InkHost)` 算出内容质心；`area = PalmBaseDiameter * ratio`，`envelope = radius * 2 + PalmExtra`，`raw = Clamp(Max(area, envelope), Min(PalmMinDiameter, max), max)`（`max` 为视口高度一半）；`ClusterSignature = GetContactSignature(contacts)`；
- `ResolvePalmDiameter(erase, geometry)`：从 `AreaCycleStart` 起经过时间不超过 `PalmSizeAdjustDuration` 时写 `erase.FrozenPalmDiameter = geometry.RawDiameter`，否则保持已冻结值；
- `GetContactSignature(contacts)`：按 `contacts.Count`、各触点 id 与 `Kind` 计算哈希；`GetEnvelopeCircle` 与 `GetCanvasCenter` 都最多使用前 20 个触点。

**`EndEraserCycle`**：记录 `active = session.Eraser?.Active ?? false`；`SealEraseBatch(session)`、`session.Eraser?.End()`、`session.Erase?.EndAreaEraseCycle()`；`active` 为真时 `RaiseOperationCompleted(InkCanvasOperation.Erase)`。该函数不移除 `session.Eraser`，移除由 `ReleaseSessionEraser` 完成。

**多橡皮**：见 §5.5 与 §6.2；落指按橡皮圆距离加入已有面积擦会话，同时落下的多指在已有橡皮附近另起可重叠会话；进入 `Erase(Active)` 时按同一圆规则分组多触点；落指形成的掌擦组不吸收批次外的已有擦除会话；移动与直径调整不合并、不拆分。工具擦除的 p 指掌擦保留不看间距的规则。

### 6.3 ViewTransform（视口变换）

`ViewTransform` 仅在 `ViewTransformEnabled` 开启且手指近乎同时落下时激活，激活后独占输入：进入时结束其余非掌擦会话并设为协作组，掌擦会话保持，同一时刻最多一个 `ViewOwner`；新触点在并拢时并入该会话，否则忽略。`ViewTransform` 由 `ViewTransformState` 与 `Gestures.cs` 管理：

- `InitGesture`：`state.Reset()` 后 `RebaseViewGesture`；
- `RebaseViewGesture`：取前两根手指位置，写 `PanPoint0`、`PinchDistance0`（单指为 0）、`InitialScale = CurrentScale`、`PanZoomAnchor`（单指取第一指，双指取中点），并以 `PinchDistance0` 初始化 `SpanFilter`；
- `UpdateViewTransform(session, timestamp)`：两指且 `LockKind == None` 时进入 `UpdatePinchTransform`，否则 `UpdatePanTransform`；
- `UpdatePinchTransform`：
  - 两指距离平方小于 `PinchLockDistance2` 时置 `LockKind = Irreversible`；
  - 未锁定时取指距，`SmoothZoom` 为真时先经 `SpanFilter.Step` 得到平滑指距，再以平滑指距与 `PinchDistance0` 之比经 `Smooth(ratio, SmoothLag)` 得到相对起点的缩放倍数 `k`；`SmoothZoom` 为假时直接取原始指距比；
  - 缩放倍数 `k` 相对 1 的偏离不超过 `PinchIntentScale`（0.1）且两指中点相对 `PanZoomAnchor` 位移平方超过 `PanZoomDisplaceThreshold2` 时置 `LockKind = Irreversible`；
  - 锁定后目标缩放取当前缩放，未锁定时取 `InitialScale * k` 限制到 `MinScale` 与 `MaxScale`；
  - 以 `PanPoint0` 到视口的锚点写 `Current.ZoomAt(anchor, targetScale).Pan(PanPoint0 - firstPoint)`，写 `PanPoint0 = firstPoint`；
- `UpdatePanTransform`：累计 `PanDisplacement += firstPoint - PanPoint0`，调用 `PanBy(PanPoint0 - firstPoint)`，写 `PanPoint0 = firstPoint`；
- `Smooth(ratio, lag)`：`lag <= 0` 返回 `ratio`；否则 `exp(log(ratio) - lag * tanh(log(ratio) / lag))`；
- `OneEuroFilter`：`Start(value)` 以该值初始化滤波值与上一输入，速度从 0 开始；`Step(input, timestamp)` 按输入速度自适应截止频率，`MinCutoff = 2` Hz、`Beta = 0.01`、`DerivativeCutoff = 2` Hz、`MaxCutoff = 25` Hz；时间差非正或为零时取 1/120 s，其余限制在 1 ms ~ 100 ms。

### 6.4 SelectionTransform（选区变换）

选区状态由画布侧字段与 `SelectionController` 共同保存，不放在 `InputSession` 的状态对象中：

- `SelectionController`：维护 `selectedStrokes`、`canvasStrokes`、`SelectedStrokesSnapshot`、`SelectedStrokesArray`、`Bounds`、`HasSelection`；`SyncCanvasStrokes`、`ApplyCanvasChanges`、`SetStrokes`、`Clear`、`RecomputeBounds`、`TransformBounds`、`Prune`、`Invalidate`、`InvalidateLasso`；
- `SelectionVisual`：选区 halo、上/下/左/右边条、旋转手柄、套索各用独立 `DrawingVisual`，按 `Selection` 坐标与 `zoom` 绘制；`ClearLasso` 清除套索；
- `SelectionInput.cs`：`SelectionGesture` 取 `None / Move / Scale / Rotate / Lasso / Rectangle / Pinch`；`SelectionDriverId` 记录驱动指；`ClassifyTouchesAgainstSelection` 统计选区内外手指数；`BeginSelectionTouch`、`UpdateSelectionTouch`、`EndSelectionTouch`、`FindSelectionDriver`、手柄命中与 halo 调度；
- `SelectionTransform.cs`：单指移动/缩放/旋转的矩阵增量；`selectionAbs`、`selectionTotal`、`selectionBoundsBase`、`flipSignX` / `flipSignY` 磁滞；`UpdateSelectionTransform`、`ApplyTransformDelta`、`ApplyScale`、`ScaleMatrix`、`RotateMatrix`；`SelectionMoveThreshold`、`FlipHysteresis`、`MinSelectionScale`；
- `SelectionPinch.cs`：双指相似变换 `BeginPinch`、`RefreshSelectionGesture`、`UpdatePinch`、`RefreshPinchBaseline`、`RebaseToMove`；触点数变化时按 `ClassifyTouchesAgainstSelection` 切换手势基线；
- `SelectionLasso.cs`：套索路径、`IncrementalLassoHitTester`、`LassoPointDistance2`、`LassoHitPercentage`；`BeginLasso`、`UpdateLassoTrack`、`EndLasso`；
- `SelectionRectangle.cs`：矩形套选；`BeginRectangle`、`UpdateRectangleTrack`、`EndRectangle`；
- `SelectionHandle.cs`：`SelectionHitResult` 枚举、手柄判定顺序与 `HitTestSelection`、`MoveEnabled`、`ResizeEnabled`、`RotateEnabled`、手柄几何；
- `SelectionEvent.cs`：`SelectionChanging`、`SelectionMoving`、`SelectionMoved`、`SelectionResizing`、`SelectionResized` 事件及 `ApplySelectionChange`；
- `SelectionCommit.cs`：`CommitTransform`、`ApplyRectTarget`、`RevertTransform`，把整段手势合并为单个 `TransformChanges` 入栈并触发 `SelectionMoved` / `SelectionResized`；
- `SelectionQuery.cs`：`SelectionBounds` 与 `Select` 公开入口；
- `Commands.Selection.cs`：旋转、翻转、方向键微调与复制副本命令。

选区手势期间新手指在 `SelectionTransform` 会话中由 `SessionManager.AttachPointer` 加入，`AddPointerToSession` 调用 `RefreshSelectionGesture` 重建基线；`TrackTouchUp` 移除手指后同样刷新。

## 7. 视图、坐标与画布

### 7.1 坐标

- **根可视坐标**：`TouchPoint.Position`、鼠标与笔 `GetPosition(this)`、`touches` 中的位置；
- **内容坐标**：`InkHost` 与 `CanvasGrid` 内的坐标，`Strokes`、选区包围盒、手势矩阵在此；
- **视口坐标**：以视口左上角为原点，`View` 与手势基线使用；
- `View(Scale, OffsetX, OffsetY)` 提供 `ToViewport`、`ToContent`、`ContentRect`、`ZoomAt`、`Pan`、`Shifted`、`Clamp`；
- 控件入口 `CurrentView`、`CurrentScale`、`OffsetX`、`OffsetY`、`CanvasSize`、`ViewportSize` 均落在 `View/View.cs` 与 `ViewState.cs`。

### 7.2 视口写入与补画布

- `WriteExternalView(view, ...)`：记录旧 `CurrentView`，`ApplyView` 后与旧值比较，变化且存在会话时 `OnExternalViewChanged`；
- `ApplyView(view, prefetchRightBottom = true, prefetchLeftTop = true)`：
  1. 非有限视图直接返回；
  2. `view.Clamp(CanvasSize, ViewportSize, MinScale, MaxScale)`；
  3. 缩放变化时写 `CanvasScale.ScaleX/ScaleY` 并 `UpdateEraserScale`；
  4. `WriteOffset(EnsureCanvasFill(view, ...))`；
  5. 视图变化时 `RaiseViewOrSelectionChanged`（按渲染帧合并通知）；
- `EnsureCanvasFill` 通过 `CanvasGrowth.FromView` 计算四边补足量：左/上按半屏余量阈值，右/下按一屏余量阈值，单次按整屏步进，最多四步；
- `ViewOrSelectionChanged` 使用 `CompositionTarget.Rendering` 合并：首个请求立即触发并挂帧，同帧后续请求合并到下一帧；卸载时解除订阅。

### 7.3 画布扩展与内容平移

- `CanvasGrowth` 记录 `Left/Top/Right/Bottom` 扩展量；`ToContain(bounds, canvas)` 计算容纳包围盒所需的四边扩展；
- `EnsureBoundsFit(bounds)`：
  - 空或非有限包围盒返回；
  - 无会话（`CanRebase`）时直接 `ApplyGrowth`；
  - 手势中存在会话时，左/上越界累加到 `pendingShift`，右/下只改尺寸立即 `ApplyGrowth`；
- `ApplyGrowth(growth)`：限制负数、更新 `InkHost.Width/Height`、`CanvasGrid.Width/Height`、`selectionVisual.Resize`；`NeedsRebase`（左/上非零）时 `ShiftContent(shift)`；
- `ShiftContent(shift)`：对 `InkHost.Strokes` 整体 `Transform`、`DocumentHost.Margin` 同步平移、修正历史项 `Translate`、重新计算并刷新选区、触发 `ContentShifted`；
- 最后一个会话结束时 `Transition` 调用 `ApplyPendingRebase` 结算手势期间登记的 `pendingShift`。

### 7.4 边缘提示与边缘滚动

- `EdgeScrollSide`：`Top`、`Bottom`、`Left`、`Right`；
- `EdgeBandContentRect(view, viewport, threshold, side)`：把视口 DIP 的 `EdgeScroll*Threshold` 折算成内容坐标热区；
- `BandHasInk`：笔画包围盒与热区严格相交（边界相接不算）；
- `BandClearDelta`：沿该侧计算让热区脱离全部相交笔画所需的最小内容位移；
- `EdgeHint.cs` 维护 `edgeBounds`、`edgeHintVisible[4]`、`UpdateEdgeHints`、`IsEdgeHintVisible(side)`、`ScrollEdgeClear(side)`；四侧阈值均为 0 时关闭提示；
- `ScrollEdgeClear(side)`：目标视图超过边界时先按需扩展画布并写偏移，使用 `DispatcherTimer` 以 `EdgeScrollTickMilliseconds`（16 ms）推进 0.18 秒过渡；
- `CancelEdgeScroll` 在触摸、鼠标按下、滚轮与 `ResetTouchState` 时中断过渡。

## 8. 渲染层

### 8.1 视觉树

```text
InkCanvasNext（UserControl）
  └─ RootGrid
     ├─ ViewportHost（Canvas，ClipToBounds）
     │  └─ TranslateHost（Grid，RenderTransform = CanvasTranslate）
     │     └─ CanvasGrid（Grid，LayoutTransform = CanvasScale）
     │        ├─ DocumentHost（Border，文档背景图像）
     │        ├─ InkHost（InkPresenter，Panel.ZIndex=36，ClipToBounds）
     │        │  ├─ multiTouchCanvas（VisualCanvas，Child，自绘 StrokeVisual 层与命中面）
     │        │  └─ Renderer.RootVisual（`InkHost.Strokes` 的干墨）
     │        ├─ SelectionLayer（Canvas，Panel.ZIndex=37，内嵌 SelectionVisual 的 VisualCanvas）
     │        └─ ShapePreviewLayer（Canvas，Panel.ZIndex=38，ShapePreviewPolyline）
     ├─ eraserLayer（VisualCanvas，Panel.ZIndex=1）
     └─ PenCursorLayer（Canvas，Panel.ZIndex=64）
```

### 8.2 内层画布与输出路径

- `InkHost` 是 `InkPresenter`，`CreateInkHost` 设置 `Child = multiTouchCanvas`、`ClipToBounds = true` 与四个 Stylus 反馈开关；不安装原生实时渲染器与 Stylus 插件；
- 主操作墨迹由 `StrokeVisual` 自绘在 `multiTouchCanvas` 上，收笔经 `InkHost.Strokes` 收集，`InkPresenter` 显示干墨。

### 8.3 `StrokeVisual` 与 `VisualCanvas`

- `VisualCanvas` 是 `FrameworkElement`，按添加顺序保存 `Visual`；`AddVisual`、`RemoveVisual`、`VisualCount`，不做布局与裁剪；命中测试覆盖整个 `RenderSize`，作为 `InkHost.Child` 时提供空白区域的输入表面；
- `StrokeVisual`：
  - 每笔一个 `ContainerVisual` 视觉根，`Opacity` 取颜色 A/255 或高亮笔 0.5；报文视觉以不透明颜色绘制，段间重叠不叠色；
  - `Stroke` 属性保存累积点集，首点描述来自传入的 `initialPoint.Description`；
  - 干墨笔锋 `dryTaper` 取构造参数；湿墨笔锋 `wetTaper` 仅在构造参数为 `{ Wet: true }` 时启用；
  - `Add(point)` 忽略与末点重合的连续重复坐标，向 `Stroke.StylusPoints` 追加点；
  - `curveSmoothing`（`StartPrimaryStroke` 在无设备压力时开启）经 `StrokeCurveInterpolator` 按固定时间步长（`StepMs = 4` ms，单段步数 1~16）对 Hermite 曲线求值，节点切线跨段接力；输出元素带 `CurvePoint` 来源标记，`StrokeVisual` 记录原始点在 `Stroke.StylusPoints` 中的下标；
  - `Redraw` 把新离开尾部的点连同上一段末点画成新的 `DrawingVisual` 追加到笔画容器，已画报文视觉保持不动；
  - 湿墨笔锋的末尾点画进可复用的尾部视觉，每次重绘替换其几何；开启 `curveSmoothing` 时尾部视觉并入未封口预览点（末点为最新真实点），关闭笔锋时也绘制预览段；
  - `BuildStroke` 在开启 `curveSmoothing` 时先调用 `interpolator.Finish` 把剩余段封口到真实末点，再在点集非空时调用 `Taper.Apply(Stroke, dryTaper)`；`FitToCurve` 开启且存在插值点时，点集按记录的下标替换为原始点集合（首点 `Description` 保留），关闭时保留全部点；
  - `Cleanup` 移除笔画容器，清空视觉与绘制状态；
  - 临时 `Stroke` `segmentStroke` 复用，仅替换 `StylusPoints`；属性 `segmentAttributes` 关闭 `FitToCurve`；
  - 笔画实际输出由 `MultiTouch.cs` 的 `StartPrimaryStroke` / `AppendTouchPoints` / `EndPrimaryPointer` 驱动。

### 8.4 笔锋与缩略图

- `Taper`：`Effective(parameters, attributes)` 在 `Enabled` 且未忽略压力时返回参数；`Apply(stroke, taper)` 在收笔后改写末端压力；`CopyRange` 按索引范围复制 `StylusPointCollection`；`Tail` 计算尾部点数；
- `TaperParameters.Wet` 仅控制湿墨阶段是否显示渐细；关闭后 `StrokeVisual` 报文视觉与尾部视觉按无笔锋绘制，`BuildStroke` 仍按 `Enabled` 应用末端渐细；
- 设备压力可用时 `StartPrimaryStroke` 传入 `taper = null`，湿墨与干墨都按设备压力成形；
- `StrokeCollectionExtension`（`Rendering/Export/StrokeExport.cs`）：`Render`、`ExportPng`、`Preview`、`PreviewEmpty`、`ContentBounds`、`NaturalBounds`、`ImageBounds`；`PreviewResult` 保存缩略图位图与拟合信息；缩略图与导出可在后台线程调用。

## 9. 历史与撤销

### 9.1 变化记录

`UndoRedo.cs` 监听 `InkHost.Strokes.StrokesChanged`：

- `added`、`removed` 各只复制一次数组，供历史项与 `StrokesChanged` 事件共用；
- `selection.ApplyCanvasChanges(added, removed)` 同步选区控制器跟踪的笔画；
- `added` 非空时 `FitBounds(e.Added.GetBounds())` 扩展画布；
- `removed` 非空时 `selection.Prune()`；
- 擦除中：`erasing = erasingSession is not null && historyEnabled`；`erasing` 为真时 `TrackEraseChange(session, added, removed)`；
- 非擦除且非重放且历史开启且有增删时入栈 `StrokeChanges`；
- 发 `StrokesChanged`、`UpdateEdgeHints`；非擦除且非重放且有新增时 `RaiseOperationCompleted(Stroke)`。

历史项：

- `StrokeChanges`：记录 `added`/`removed`，`TrackAdded` / `TrackRemoved` 在同批次内抵消相反项；`Apply` 删除应删并加入应加，`Revert` 反向执行，执行前按画布现状挑出可执行项；
- `TransformChanges`：记录目标笔画与整段 `Matrix delta`；`Apply` 执行 `Transform`，`Revert` 用逆矩阵；`Translate(shift)` 用 `backward * delta * forward` 修正整体内容平移；
- `AttributeChanges`：记录多笔的 `(Stroke, Before, After)`，`Apply` 写新属性，`Revert` 写旧属性；
- `HistorySnapshot`：保存 `IHistoryChange[] Changes` 与 `Position`。

### 9.2 擦除批次

`UndoRedo.Erase.cs` 维护：

- `Dictionary<InputSession, StrokeChanges> eraseBatches`：每个擦除会话的累积批次；
- `InputSession? erasingSession`：由 `Eraser.Update` / `Eraser.Rebase` 在命中测试窗口调用 `owner.BeginEraseRecording(Session)` 写入，`EndEraseRecording` 清空；
- `TrackEraseChange(session, added, removed)` 通过 `GetEraseBatch(session)` 读取或新建批次；首次建批次时截断重做栈；
- `SealEraseBatch(session)` 移除该会合并对有增删的批次调用 `PushChange`；无参 `SealEraseBatch()` 按在册会话顺序封口全部，外部笔画改动入栈前也先封口全部累积批次；
- `Undo` / `Redo` 入口先 `SealEraseBatch()`，再以 `applyingUndoRedo` 保护重放；`SwapHistory` 用于多页历史交换。

`RaiseOperationCompleted`：`StrokeChanges` 新增且非擦除重放时发 `Stroke`；`EndEraserCycle` 中原 `Eraser.Active` 为真时发 `Erase`；擦除批次的笔画增删不单独触发 `OperationCompleted`。

### 9.3 笔画删除入口

`StrokeErasing` 事件在删除前触发，可设置 `Cancel`：

- `RemoveStrokes` 逐个触发事件，取消的保留，剩余统一 `Remove`；
- `ReplaceErasedStroke` 触发事件后 `Replace([stroke], replacement)`；
- `DeleteSelected`、`CutSelected` 与擦除命中替换共用该入口；撤销与重做重放直接改集合，不经过该事件。

## 10. 调试与扩展

- `CaptureDebugSnapshot()` 读取：`touches` 快照（id、owner 索引、Kind、Position、Size、是否合成）、`IsGestureActive`、当前 `Snapshot` 工具、`PenInverted`、输入仲裁状态（`TouchCount`、`MouseDown`、`MouseAccepted`、`PenDown`、`PenAccepted`、`StrokeKind`、`IsStylusCaptured`）、`View`、`CanvasSize`、`ViewportSize`、笔画数、`Undo` / `Redo` 位置、笔属性与全部会话快照；
- 会话快照包含 `Position`、冻结 `Tool`、`Traits`、指针 ID 字符串、`Fingers` / `Palms`、`HasPrimaryVisual`、`Primary`（`StampArmed` 为会话任意指针武装的汇总值）、`Erase`（含 `PalmDebugSnapshot`）、`View`、`Selection`、`Eraser`；
- `PalmErase.Debug.cs` 只读计算 `CapturePalmDebug`，生产输入路径不调用；
- `DebugVisual` 宿主侧读取快照，按会话展示状态；
- `Automation.cs` 提供 `InkCanvasNextAutomationPeer`；`Extensibility.cs` 暴露 `DefaultStylusPointDescription`。

## 11. 关键约束与当前边界

### 11.1 当前约束

1. **位置是行为坐标**：行为规则读取 `InputSession.Position` 与对应行为状态；`SessionPosition` 由 `SessionState` 直接构造，线擦与面积擦各占独立名义状态；
2. **触点归属唯一**：纳入触点只属于一个 `InputSession`，新增与移除只经 `SessionManager.AttachPointer` / `DetachPointer`，归属表 `owners` 与会话 `Pointers` 同步；
3. **迁移顺序**：所有迁移经 `EdgeTable` 与 `ApplyEdge`；退出边先执行 `ExitSlots` 与资源释放，迁移边按 `ExitSlots → 状态写入 → EnterSlots` 执行；规则边与归并步骤经 `TransitionPlan` 提交；
4. **独占资源**：`ViewTransform` 激活时结束其余非掌擦会话并独占输入与 `ViewOwner`，后续触点并拢并入该会话、否则忽略；`SelectionTransform` 占用 `SelectionOwner`；共享写 `Primary` / `Erase` 不占槽；
5. **最后会话结算**：视图与选区会话期间不补画布余量、不刷新边缘提示；最后一个会话退出时统一 `ApplyIdleMode`、`ApplyPendingRebase`、`ApplyView` 与 `UpdateEdgeHints`；
6. **捕获重入**：批量释放捕获期间 `releasingCaptures` 抑制 `LostTouchCapture` 重入；
7. **多橡皮**：每个面积擦会话持有独立橡皮圆；落指按圆距离加入或新建，同时落下的多指在已有橡皮附近另起可重叠会话；进入 `Erase(Active)` 的多触点按同一圆规则分组；落指时形成的掌擦组不吸收批次外的已有擦除会话；移动与直径调整不合并、不拆分；
8. **手掌**：手掌触点来自真实触摸尺寸与聚类；`UsesEraserCycle` 区分 Palm 与 Tool 擦除；手掌面积直径与包络直径取大者并限制到 `[PalmMinDiameter, EraserParameters.DiameterMax]`；直径在 `PalmSizeAdjustDuration` 内调整，之后冻结；手掌簇成员签名变化时在新中心 `Rebase`；
9. **图章**：图章动作只在 `Primary` 会话按指针抬手位置写入；`StampArmed` 属于 `SessionPointer`；图章多指待定在未移动时逐指落章，位移超过 `SimultaneousTouchMoveTolerance` 后清全部武装，并拢同批转视口变换；单指移动保留武装；`TryStamp` 读取会话冻结工具；
10. **自绘标志**：进入自绘主操作必须经 `EnterCustomPrimaryPipeline` 设置 `primary.CustomPipeline = true`；
11. **橡皮按会话持有**：`EnsureSessionEraser` / `ReleaseSessionEraser` 管理主 `Eraser` 的 `primaryEraserOwner` 与每会话次级 `Eraser`；离开 `Erase` 或未使用擦除周期时释放；
12. **近乎同时落指**：按下记录 `DownPosition`、`DownTick`，移动维护 `MaxMove2`；`IsNearSimultaneous` 要求仅手指、按下时刻跨度不超过 `SimultaneousTouchWindow` 毫秒且每个手指 `MaxMove2` 不超过 `SimultaneousTouchMoveTolerance2`；视口变换与多指擦激活、选区转视口或擦除、工具擦除合并都要求该条件，逐个落下的手指按当前工具处理；图章多指轻击先按待定保留，位移超过容差后按 `DownTogether` 与并拢判定是否转视口变换；落指批次按位置分组由 `TouchGrouping` 完成，前 N 指忽略位置、其余取阈值内最近组，不合并、不拆分已有组；
13. **采样点顺序**：`Pending` 主操作在按下与每次移动时按事件采样规则把采样点存入 `SessionPointer.PrimarySamples`，激活时一次性成为笔画开头；后续 Move / Up 按同一规则追加；WPF 原生触摸有报文点时只取报文点，空抬起与上一事件同位置时不补当前点；`StrokeVisual.Add` 与 `TouchSamples` 丢弃连续重复坐标；
14. **压力优先级**：`UsesDevicePressure` 要求 `Pen.UseDevicePressure` 开启且平板支持压力；存在设备压力时设备压力优先于尾部渐细，湿墨与干墨均不叠加笔锋；无设备压力时压力取 `DefaultPressure`，湿墨按 `Taper.Enabled && Taper.Wet` 渐细，干墨按 `Taper.Enabled` 渐细。

### 11.2 当前边界

- **内层宿主无原生编辑**：`InkHost` 为 `InkPresenter`，笔杆按钮擦除未接入自绘擦除输出；输入只经触摸事件流程进入状态机，笔画由 `StrokeVisual` 手动收集并提交到 `InkHost.Strokes`；
- **手写笔压力**：`CanvasPreviewStylusDown` / `MoveFrom` 读取 `StylusEventArgs` 采样点压力，经 `DevicePressure.Map` 换算后写入 `SyntheticTouchDevice`；`PenPointer` 的合成触点把压力带入采样点；不支持压力或关闭 `UseDevicePressure` 时压力固定为 `0.5`；
- **图章与多会话**：`IsStampStart` 以 `HasStampTarget(tool)` 为前提（克隆需选区、粘贴需剪贴板墨迹），目标缺失时仍按普通准入分支处理；图章按指针维护 `StampArmed`，多指轻击不移动时各指各落一章；
- **手掌尺寸依赖设备**：`TouchPoint.Size` 为 0 或 1×1 的设备不会判为手掌触点，行为退化为按触点数量的擦除与平移；
- **只读导航**：只读触摸建立 `ReadOnly` 待定会话，规则只允许并拢多指进入 `View`，单指与手掌保持待定；只读模式不按工具分派；鼠标与手写笔在只读时不建立合成触点；
- **包络上限**：`GetEnvelopeCircle` 与 `GetCanvasCenter` 只统计排序后的前 20 个触点；`GetPalmBox`、`BuildPalmCluster` 与 `GetContactSignature` 遍历全部会话触点；
- **手掌簇与包络集合**：`GetPalmBox` 使用 `BuildPalmCluster` 选出的手掌簇，`GetEnvelopeCircle` 与 `GetContactSignature` 使用会话全部触点；
- **选区状态位置**：`SelectionGesture`、`SelectionDriverId`、`selectionAbs`、`selectionTotal` 等仍为画布字段，不进入独立会话状态对象；
- **历史**：每个 `InputSession` 独立累积擦除批次，封口时入栈；线擦标记由画布级共享表管理；
- **调试快照**：`DebugSnapshot.Sessions` 包含全部会话与各自冻结工具，`SameAs` 比较会话、触点、工具、输入、视图与计数；
- **形状逐指**：形状工具不进入视口变换与多指绘制，每根手指独立会话与草稿；其他模式的多指行为按 `AllowsMultiDraw` 与通用规则处理。
