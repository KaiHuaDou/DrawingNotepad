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
                    └─ AdmitPointer（Coordination / Eraser 分组 / 图章启动）
                          └─ InputSession（SessionManager 管理）
                                ├─ UpdateSessions / Rules
                                └─ Transition（ExitSlots / EnterSlots）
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
| `Core/Session/Session.cs` | `BehaviorKind`、`SessionPhase`、`EraseSource`、`ViewLockKind`、`ResourceClaim`、`SessionPosition`、`InputSession` 与各行为状态 |
| `Core/Session/SessionManager.cs` | 会话集合、指针归属 `owners`、`ViewOwner` / `SelectionOwner` 独占槽、`AttachPointer` / `DetachPointer`、`Snapshot` |
| `Core/Session/SessionArbiter.cs` | `UpdateSessions`、`UpdateSession`、`ApplyTarget`、`FlushCurrent`、`DispatchMove`、`OnExternalViewChanged` |
| `Core/Session/SessionArbiter.Admission.cs` | `AdmitPointer`、图章入口、`AdmitActiveEraser`、分组查询、`StartTask`、`RoutePointerDown` |
| `Core/Session/SessionArbiter.Rules.cs` | 纯函数规则表：`ReconcilePending`、`ReconcilePrimary`、`ReconcileErase`、`ReconcileView`、`ReconcileSelection` |
| `Core/Session/SessionArbiter.Transitions.cs` | `StartSession`、`Transition`、`ExitSlots`、`EnterSlots`、`ReleaseBehaviorState`、`ReleaseSessionResources` |
| `Core/Session/Coordination.cs` | `CoordinationMode`、`CoordinationGroup`、`EraserCommitted`、`IsWithinCluster`、`EnterCollaboration`、`EnterEraserCommit`、`ResetCoordination` |
| `Core/Session/Traits.cs` | `ToolSnapshot`、`SessionTraits`、`UsesEraserCycle`、`HandlesEvent` |
| `Input/Touches.cs` / `TouchContacts.cs` | 触点结构与集合纯函数：计数、首指、主触点、最大距离、捏合点、包络圆、画布质心 |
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
| `Input/Mouse.cs` | 鼠标 Preview 事件、滚轮、合成鼠标触点、图章目标查询与 `TryStamp` |
| `Input/Pen.cs` | 手写笔 Preview 事件、`UsesPenTouch`、合成笔触点、中间采样点搬运 |
| `Input/PenBarrel.cs` | 笔杆按钮状态与 `BeginBarrelErase` |
| `Input/DevicePressure.cs` | 手写笔设备压力映射纯函数 `Map` |
| `Input/TouchSamples.cs` | 触摸事件采样点展开与连续重复坐标过滤 |
| `Input/PenCursor.cs` / `PenCursorHost.cs` | 笔悬浮光标绘制与窗口挂接 |
| `Behaviors/Primary/MultiTouch.cs` | `StrokeVisual` 自绘管线、主操作输出启动、`AppendTouchPoints`、`EndPrimaryPointer` |
| `Behaviors/Primary/Shapes.cs` | 形状草稿、预览与提交 |
| `Behaviors/Primary/LaserPen.cs` / `LaserStroke.cs` | 按指针保存激光轨迹、寿命计时与视觉 |
| `Behaviors/Erase/Eraser.cs` | 单个 `Eraser`：增量命中测试器、反馈圆、标签、记录标记、`Update` / `Rebase` / `End` / `Detach` |
| `Behaviors/Erase/Eraser.Session.cs` | 每会话橡皮分配与释放、`UpdateAreaErasers`、多指与掌擦几何、`EndEraserCycle` |
| `Behaviors/Erase/Eraser.Groups.cs` | `SplitEraserGroups` 与 `BuildContactGroups`：进入 Active 时按间距拆分橡皮组 |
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
| `History/UndoRedo.Erase.cs` | 每会话擦除批次与封口 |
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
- `Kind`：`TouchKind.Finger` 或 `TouchKind.Palm`。

`touches` 为 `OrderedDictionary<int, TouchContact>`，按按下顺序保存全部在屏触点；`touchStarts` 保存非手掌触点的按下位置。`TouchDevice.Deactivated` 事件由 `SubscribeDeactivated` 登记，设备停用时转 `RemoveDevice`。

手掌分类在真实触摸按下时由 `ShouldTreatAsPalm` 判断：

- `Snapshot.IsReadOnly` 或 `IsUsableContactSize` 不通过时返回 `false`；
- 尺寸有效范围为宽高均在 `20 ~ 2000` 视口 DIP 之间；
- `IsPalmSize` 要求长边大于 `PalmMinWidth` 且短边大于 `PalmMinHeight`；
- 与已有手掌触点的距离不超过 `PalmMergeDistance` 时也判为手掌；
- 其余情况走 `TryClusterToPalm`：收集距离不超过 `PalmMergeDistance` 的有效尺寸手指触点，若这些触点与当前触点的面积和大于 `PalmMinWidth × PalmMinHeight`，把这些已有触点改成 `TouchKind.Palm` 并刷新视口与选区手势基线。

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
8. `UpdateSessions`；
9. `RoutePointerDown` 完成捕获、Pending 形状或激光启动、Active 主操作指针加入，`Pending` 墨迹记录按下采样点；
10. `UpdateAreaErasers`。

**`CanvasPreviewTouchMove`**：

1. 更新 `touches[id]` 的位置、尺寸与最大位移平方 `MaxMove2`，并同步所属会话 `UpdateContact`；
2. 手掌触点：直接 `UpdateSessions`、`e.Handled = true`、`UpdateAreaErasers`，不进入行为移动分发；
3. 其他触点：`DispatchMove(owner, e)`；`Pending` 墨迹在 `UpdateSession` 前把本次报文采样点追加到指针采样列表；`HandlesEvent(owner)` 为真时设置 `e.Handled`；最后 `UpdateAreaErasers`。

**`CanvasPreviewTouchUp`**：

1. `FlushSelectionFrame`；
2. 读取所属 `owner`、`wasHandled = owner is not null && HandlesEvent(owner)`、`isPalm`；
3. 非手掌且 `owner` 为 `Primary`：
   - 形状属于当前指针：更新终点并 `CommitShape`；
   - `primary.StampArmed` 且 `TryStamp(position)`：在抬手位置写入克隆或粘贴图章；
   - 激光仍有当前轨迹：`Laser.End`；
   - 自绘笔画仍有指针输出：`AppendTouchPoints`，抬起点压力沿用设备当前压力；
   - `EndPrimaryPointer` 结束该指针笔画；
4. `RemoveDevice`：合成设备回调结束仲裁，真实设备结束触摸仲裁；`TrackTouchUp` 从 `touches`、`touchStarts`、会话 `Pointers` 移除，必要时重建视口或选区基线；
5. `UpdateSessions` 与 `UpdateAreaErasers`。

**其他结束路径**：

- `CanvasLostTouchCapture`：非 `releasingCaptures` 时移除设备、重置合成指针并刷新橡皮；
- `CanvasTouchLeave`：未捕获到 `InkHost` 时移除设备并刷新橡皮；
- `ResetTouchState`：清合并帧、释放全部设备捕获与订阅、重置各会话掌擦状态、依次把全部会话迁移到空、清空触点与会话表、重置协作、合成指针、笔光标、输入仲裁、笔捕获、选区手势、形状与边缘滚动。

### 3.5 鼠标与手写笔

**鼠标**（`Input/Mouse.cs`）：

- `CanvasPreviewMouseDown`：复位边缘滚动与笔光标；`UseDefaultCommands` 为真时聚焦；由笔提升的鼠标事件跳过；其余调用 `BeginMouseContact`；
- `BeginMouseContact`：仲裁拒绝时只记录按下；接受后取消低优先级输入、`arbiter.Begin(Mouse)`；只读直接返回；存在会话或在屏触点时拦截鼠标事件；否则 `MousePointer.Down(position)`；选择模式下调用 `InkHost.CaptureMouse()`；
- `CanvasPreviewMouseMove` / `Up`：指针仍按下时转发 `MousePointer.Move`/`Up`，抬起后结束鼠标仲裁并释放鼠标捕获；
- 滚轮：按 `WheelAction` 与修饰键换算为缩放、横向滚动或纵向滚动；
- `HasStampTarget` / `TryStamp`：克隆要求有选区，粘贴要求剪贴板含墨迹；`TryStamp` 按 `Clone` 或 `Paste` 调用 `StampCloneAt` / `StampPasteAt`。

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

`SessionPosition` 是只读记录结构：

- `Kind`：`Primary`、`Erase`、`ViewTransform`、`SelectionTransform`；
- `Phase`：`Pending`、`Active`；
- `Source`：仅 `Erase` 使用，取 `Tool` 或 `Palm`；
- 派生属性：
  - `IsPalmErase`：`Erase` 且 `Source == Palm`；
  - `IsToolErase`：`Erase` 且 `Source == Tool`；
  - `AreaEraseHost`：`Primary` 或 `ToolErase`；
  - `Claim`：`Primary`、`Erase` 取 `ResourceClaim.InkWrite`；`ViewTransform` 取 `View`；`SelectionTransform` 取 `Selection`。

工厂：`Primary(phase)`、`Erase(phase, source)`、`ViewActive`、`SelectionActive`。

### 4.2 `InputSession`

`InputSession` 保存一个触点组及其行为状态：

| 成员 | 说明 |
| --- | --- |
| `Position` | 当前 `SessionPosition` |
| `Kind` / `Phase` | `Position` 的派生读取 |
| `Contacts` | 本会话触点，按按下顺序保存在 `OrderedDictionary<int, TouchContact>` |
| `Pointers` | 本会话指针输出 `SessionPointer` |
| `Primary` | `PrimaryState?`：`CustomPipeline`、`StampArmed`、`Shape` |
| `Erase` | `EraseState?` |
| `View` | `ViewTransformState?` |
| `Eraser` | 本会话独占的 `Eraser?` |
| 派生属性 | `Traits`、`BlocksNativeInput`、`OverridesEditing`、`AreaEraseHost`、`HasPrimaryVisual` |
| 方法 | `AddPointer`、`UpdateContact`、`RemovePointer`、`ContainsPointer`、`TryGetPointer`、`SnapshotPointerIds`、`BeginPalmEraseLifetime`、`ResetPalmEraseLifetime`、`ResetPalmState` |

关联类型：

- `SessionPointer`：仅 `Primary` 输出 `PrimaryPointer?`；
- `PrimaryState`：`CustomPipeline`、`StampArmed`、`ShapeDraft? Shape`；
- `PrimaryPointer`：`StrokeVisual? Stroke`；
- `ShapeDraft`：`PointerId`、`Start`、`End`、`Kind`；
- `EraseState`：`PalmCluster`、`AreaEraseUsed`、`AreaEraseCycle`、`AreaClusterSignature`、`FingerClusterSignature`、`AreaCycleStart`、`FrozenPalmDiameter`，以及 `BeginAreaEraseCycle` / `EndAreaEraseCycle`；
- `ViewTransformState`：`PanPoint0`、`PanZoomAnchor`、`InitialScale`、`PinchDistance0`、`PanDisplacement`、`LockKind`，`Reset` 还原初值。

`SessionPosition` 元数据：

- `BlocksNativeInput`：`ViewTransform`、`SelectionTransform`、`Primary` 且 `CustomPipeline` 为真；
- `OverridesEditing`：`ViewTransform`、`Primary` 且 `CustomPipeline` 为真、`Erase` 且 `Source == Palm` 且 `Phase == Active`；
- `UsesEraserCycle(state)`：`IsPalmErase` 或（`IsToolErase` 且当前模式不是 `EraseStroke`）；
- `HandlesEvent(state)`：`BlocksNativeInput`、`UsesEraserCycle`、图章模式下 `Primary` 会话为真。

### 4.3 `SessionManager`

`SessionManager` 保存：

- `sessions`：按加入顺序保存 `InputSession`，对外暴露 `All`、`Count`、`Snapshot()`、`Contains()`；
- `owners`：`Dictionary<int, InputSession>` 指针归属表，`Owner(id)` 查询；
- `ViewOwner` / `SelectionOwner`：两个独占槽位；
- `AttachPointer(session, id, contact)`：同时写入 `session.Contacts/Pointers` 与 `owners[id]`；
- `DetachPointer(session, id)`：从会话与归属表同时移除；
- `Add` / `Remove`：加入或移除会话，维护槽位与归属索引；
- `UpdatePosition(session, previous, current)`：位置占用资源变化时释放旧槽、占用新槽；
- `HasExclusiveConflict(requesting, target)`：按目标 `Claim` 检查 `ViewOwner` / `SelectionOwner` 是否被其他会话占用。

`SessionManager` 不提供按行为类型查找会话的方法。

### 4.4 `Coordination`

`CoordinationMode` 取 `Independent` 或 `Collaborative`：

- `Independent`：每个指针可以独立开启任务；唯一既有会话与新触点距离在 `TouchSpacingThreshold` 内时进入协作态；
- `Collaborative`：`CoordinationGroup` 指向唯一共享触点组；
- `IsWithinCluster(session, contact)`：触点与组内任一触点距离不超过 `TouchSpacingThreshold` 时为真；
- `EraserCommitted`：任意 `Erase(Active)` 会话建立时置位，直到全部触点抬起或 `ResetCoordination` 清零；
- `ResetCoordination`：回到 `Independent`，清空 `CoordinationGroup` 与 `EraserCommitted`；
- `EnterCollaboration` / `EnterEraserCommit` / `ReleaseCoordinationGroup` 分别修改协作态、橡皮提交标记与协作组引用。

## 5. 准入、规则与迁移

### 5.1 `AdmitPointer`

`AdmitPointer(id, canvasPos)` 的分支顺序：

1. 读取 `touches[id]`，不存在返回空；
2. `ViewOwner` 存在（ViewTransform 会话激活）：`CanAdmitToSession(viewOwner, contact)` 为真则并入该会话，否则返回空；
3. `TryFindNearestEraserContact(contact.Position, PalmMergeDistance2, out eraserOwner)` 命中任意 `Erase` 会话（`Pending` 或 `Active`）：`AttachPointer(eraserOwner, id)`；
4. `IsStampStart(contact)` 为真：
   - 条件为非手掌、`Snapshot.IsStamp`、当前没有 `StampArmed` 的 `Primary` 会话、`HasStampTarget()` 为真；
   - `StartTask` 新会话；
5. `EraserCommitted` 为真：进入 `AdmitActiveEraser`；
6. `Coordination == Independent`：
   - 当前只有一个会话且 `IsWithinCluster` 为真：`ShouldStartSeparateTask(existing, contact)` 为真则 `StartTask`，否则 `EnterCollaboration(existing)` 并 `AttachPointer`；
   - `Snapshot.IsAreaErase` 且已有会话：`EnterEraserCommit` 后进入 `AdmitActiveEraser`；
   - 其余 `StartTask`；
7. `CoordinationGroup` 存在：`ShouldStartSeparateTask(collaborative, contact)` 为真则 `StartTask`；否则与组内触点并拢则 `AttachPointer`，否则返回空；
8. 其余 `StartTask`。

`ShouldStartSeparateTask(session, contact)`：非手掌触点、目标会话为 `Primary(Pending)` 且 `IsNearSimultaneous(session, contact)` 为假时为真；逐个落下的手指各自新建 `Primary(Pending)` 会话。

`AdmitActiveEraser(id, contact, canvasPos)`：

- 进入前已在 `AdmitPointer` 中按 `PalmMergeDistance` 并入最近的 `Erase` 会话（`Pending` 或 `Active`）；
- 阈值外的手掌新建 `Erase(Active, Palm)` 会话；
- 阈值外的手指调用 `StartTask` 按当前 `Snapshot` 新建会话，当前工具为擦除时进入工具擦除，否则按工具进入主操作或选区；
- 查询 `TryFindNearestEraserContact(position, maxDistance2, out owner)` 遍历全部 `Erase` 会话，候选包含手指与手掌触点，阈值取 `PalmMergeDistance`；
- `StartEraserSession` 新建会话、`StartSession` 后 `CaptureAll`。

`StartTask`：

- 手掌触点：`Snapshot.IsSelectionEntry && selection.HasSelection && selection.Bounds.Contains(canvasPos)` 时返回空；否则新建 `Erase(Active, Palm)` 会话，协作态下写入 `CoordinationGroup`；
- 手指触点：`Select` 会话入口新建 `SelectionActive` 并 `EnterCollaboration`；擦除工具新建 `Erase(Pending, Tool)`；其他工具新建 `Primary(Pending)`；协作态下把新会话写入 `CoordinationGroup`。

### 5.2 `UpdateSession` 与规则表

`UpdateSessions` 遍历 `sessions.Snapshot()`，跳过遍历中已移除的会话，逐个调用 `UpdateSession`。

`UpdateSession(session)`：

1. `Contacts.Count == 0`：`Transition(session, null)`；
2. 计算 `(count, palmCount) = CountTouches(Contacts)`，先查 `IsPalmTakeover(session, count, palmCount)`，为真时目标为 `Erase(Active, Palm)`；
3. 计算：
   - `d2 = GetMaxDistance2(contacts, count)`：手指触点的最大两两距离平方；
   - `l2 = TouchSpacingThreshold2`；
   - `c2 = TouchDisplacementThreshold2`；
   - `x2 = Get1stFingerDispl2(contacts, touchStarts)`；
   - `simultaneous = contacts.IsNearSimultaneous(options.SimultaneousTouchWindow, options.SimultaneousTouchMoveTolerance2)`；
   - `tool = Snapshot`；
   - `canEnterMultiDraw = tool.AllowsMultiDraw && (!MultiDrawFromDrawOnly || (Primary && Active))`；
   - `palm = tool.EraseByPalm && count >= options.PalmEraseFingers`；
   - `selectionAllInside` / `selectionMixed`：`tool.IsSelectionEntry && count >= 2` 时用 `ClassifyTouchesAgainstSelection`；
4. 按 `session.Position.Kind` 调用 `ReconcilePrimary` / `ReconcileErase` / `ReconcileView` / `ReconcileSelection`；
5. `ApplyTarget`：目标空则 `Transition(session, null)`；与当前位置相同返回；独占冲突返回；否则 `Transition`。

规则表（`SessionArbiter.Rules.cs` 纯函数）：

   - `ReconcilePending(kind, count, d2, l2, c2, x2, palm, simultaneous, canEnterMultiDraw, multiDrawFromDrawOnly, viewTransformEnabled, tool)`：
  - `count == 0` 返回空；
  - `count == 1 && x2 > c2`：`Erase` 返回 `Erase(Active, Tool)`，否则 `Primary(Active)`；
  - `count >= 3 && palm && simultaneous && (d2 <= l2 || tool.IsErase)`：返回 `Erase(Active, Palm)`；
   - `count >= 2 && d2 <= l2 && simultaneous && viewTransformEnabled`：返回 `ViewActive`；
  - `count >= 2 && d2 > l2 && canEnterMultiDraw`：返回 `Primary(Active)`；
   - `count >= 2 && d2 > l2 && multiDrawFromDrawOnly && tool.AllowsMultiDraw && simultaneous && viewTransformEnabled`：返回 `ViewActive`；
  - 其余：`Erase` 返回 `Erase(Pending, Tool)`，否则 `Primary(Pending)`。
- `ReconcilePrimary`：`Pending` 走 `ReconcilePending`；`Active` 时 `count == 0` 返回空，否则保持 `Primary(Active)`。
- `ReconcileErase`：
  - `Pending`：`eraserLocked`（`EraserCommitted`）为真返回 `Erase(Active, 当前 Source ?? Tool)`，否则走 `ReconcilePending`；
  - `Source == Palm`：`touchCount == 0` 返回空，否则保持 `Erase(Active, Palm)`；
  - 其他：`count == 0` 返回空，否则保持 `Erase(Active, Tool)`。
- `ReconcileView`：`count == 0` 返回空；`count >= 3 && palm && simultaneous && (d2 <= l2 || tool.IsErase)` 返回 `Erase(Active, Palm)`；其余保持 `ViewActive`。
- `ReconcileSelection`：
  - `count == 0` 返回空；
  - `count >= 3 && selectionMixed`：保持 `SelectionActive`；
  - `count >= 3 && selectionAllOutside && palm && d2 <= l2 && simultaneous`：返回 `Erase(Active, Palm)`；
   - `count >= 3 && selectionAllOutside && d2 <= l2 && simultaneous`：`viewTransformEnabled` 为真返回 `ViewActive`，否则返回 `SelectionActive`；
   - `count == 2 && selectionAllOutside && d2 <= l2 && isPathGesture && simultaneous`：`viewTransformEnabled` 为真返回 `ViewActive`，否则返回 `SelectionActive`；
  - `count >= 2 && selectionAllOutside && d2 > l2 && canEnterMultiDraw && simultaneous`：返回 `Primary(Active)`；
  - 其余保持 `SelectionActive`。

`IsPalmTakeover(state, fingerCount, palmCount)`：

- `palmCount == 0` 或 `!Snapshot.EraseByPalm` 返回 `false`；
- `SelectionTransform`：`AllContactsOutsideSelection(state.Contacts)`；
- `Pending`：`true`；
- `ViewTransform`、`Primary Active`、`ToolErase Active`：均要求 `fingerCount == 0`；
- 其他返回 `false`。

### 5.3 `StartSession` / `Transition`

**`StartSession(session, target)`**：

1. 写入 `Position`、按目标 `Kind` 建立 `Primary` / `Erase` / `View` 状态；
2. 目标为 `Erase(Active)` 时 `EnterEraserCommit()`；
3. `sessions.Add(session)`；
4. `EnterSlots(null, target, false, ...)`；
5. `SplitEraserGroups(session)`。

**`Transition(session, to)`**：

- `to == null`：
  1. 记录 `lastSession = sessions.Count == 1`、`hadOverride = session.OverridesEditing`；
  2. `ExitSlots(session, null, false)`；
  3. `ReleaseSessionResources(session)`：释放行为状态、清空 `Primary/Erase/View`、`ReleaseSessionEraser`；
  4. `ReleaseCoordinationGroup(session)`、`sessions.Remove(session)`；
  5. 最后一个会话：`ApplyIdleMode(DrawingAttributes.Mode)`、`ApplyView(CurrentView.Shifted(ApplyPendingRebase()))`、`UpdateEdgeHints()`；
  6. 非最后会话但旧会话覆盖编辑模式且已无其他覆盖会话：`ApplyIdleMode(..., cancelShapes: false)`。
- `to != null`：
  1. 与当前相同直接返回；
  2. 断言目标 `Claim != None`；
  3. 计算 `wasOverride`、`multiEntry = IsPrimaryMultiEntry(session, target)`；目标为 `ViewTransform` 时 `EndOtherSessions(session)` 结束其余会话；
  4. `ExitSlots(session, target, multiEntry)`；
  5. 按目标 `Kind` 决定复用同行为状态或新建 `PrimaryState` / `EraseState` / `ViewTransformState`；
  6. 行为种类变化时 `ReleaseBehaviorState(session, from.Kind)`（离开 `Erase` 会 `ReleaseSessionEraser`）；
  7. 先写 `session.Position`、`sessions.UpdatePosition(session, from, target)`，再写 `session.Primary/Erase/View`；
  8. 目标为 `Erase(Active)` 时 `EnterEraserCommit()`；目标为 `ViewTransform` 时 `EnterCollaboration(session)`；
  9. `EnterSlots(from, target, multiEntry, ...)`；
  10. `SplitEraserGroups(session)`；
  11. 旧会话覆盖编辑模式且当前未覆盖、无其他覆盖会话时 `ApplyIdleMode(..., cancelShapes: false)`。

**`ExitSlots(from, to, multiEntry)` 顺序**：

1. `Primary` 且 `CustomPipeline`：`EndMultiTouch(from)`；
2. `SelectionTransform`：目标非空且当前是路径手势时 `ResetSelectionGesture`、`selectionVisual.ClearLasso`；然后 `EndSelectionTouch`；
3. 擦除周期：`UsesEraserCycle(from) && !UsesEraserCycle(to)` 时 `EndEraserCycle(from)`；
4. `from.Position.IsPalmErase && Active`：`from.ResetPalmEraseLifetime()`；
5. `to == null`：`ReleaseAll(from)`；
6. 离开 `Primary` 且目标不是 `Primary`：`from.ClearPrimarySamples()` 清未起笔采样与设备压力标记；
7. 离开 `Primary` 且目标不是 `Primary`：存在 `Shape` 时 `CancelShape`；`from.Position.Phase == Pending && to != null` 时 `Laser.CancelActive`，否则 `Laser.EndActive`；`leaving.StampArmed = false`。

**`EnterSlots(from, to, multiEntry, session, primary, erase, view)`**：

1. `from == null` 且目标 `Primary(Pending)` 且 `Snapshot.IsStamp` 且 `primary != null`：`primary.StampArmed = true`；
2. `to` 为 `Pending` 的 `Primary` / `Erase` 且 `Snapshot.WantsPreemptiveCapture`：`CaptureAll(session)`；
3. `activation`（`Primary Pending -> Active`，或 `Erase Pending Tool -> Active Tool`）且 `WantsPreemptiveCapture`：`CaptureAll(session)`；
4. 按目标 `Kind`：
   - `SelectionTransform`：`CaptureAll`、`BeginSelectionTouch`；
   - `ViewTransform` 首次进入：`ReleaseAll`、`CaptureAll`、清 `view.PanDisplacement`、`ApplyView(CurrentView, prefetchLeftTop: false)`；有 `view` 时 `InitGesture`；
   - `Erase` Active 且 `Source == Palm`：`session.BeginPalmEraseLifetime()`、`ReleaseAll`、`CaptureAll`；
   - `Primary Active` 且 `multiEntry`：`EnterCustomPrimaryPipeline(session, primary)`；
   - `Primary Active` 且 `activation`：当 `Snapshot.IsInk && !primary.CustomPipeline` 时 `EnterCustomPrimaryPipeline`。

### 5.4 主操作管线与分流

- `EnterCustomPrimaryPipeline(session, primary)`：
  - `ReleaseAll`、`CaptureAll`；
  - `StartPrimaryOutputs(session)`；
  - `primary.CustomPipeline = true`；
  - 图章模式把 `primary.StampArmed` 置 `false`。
- `JoinPrimaryPointer(session, primary, touchId, canvasPoint, usesDevicePressure)`：
  - 形状或图章：图章时清 `primary.StampArmed`，返回；
  - 激光：为该指针启动轨迹并置 `CustomPipeline = true`；
  - 不满足 `Snapshot.AllowsMultiDraw` 返回；
  - `!primary.CustomPipeline` 时进入 `EnterCustomPrimaryPipeline`；已经自绘且该指针没有笔画时 `StartPrimaryStroke`。
- `EndMultiTouch(session)`：对会话内所有指针 ID 调 `EndPrimaryPointer`，把各自 `StrokeVisual` 提交为笔画并清理视觉。
- `FlushCurrent`：遍历会话快照：`Primary` 调 `FlushPrimary`（`CustomPipeline` 时 `EndMultiTouch`）；`Erase` 调 `EndEraserCycle`；`SelectionTransform` 调 `EndSelectionTouch`。
- `FlushSession` 同样按 `Kind` 分发。

### 5.5 多指橡皮拆分

`SplitEraserGroups(session)` 只在以下条件调用：`StartSession` 与 `Transition` 结束时；条件为 `Position.Kind == Erase && Phase == Active && Contacts.Count > 1`。

`BuildContactGroups(session, ids)` 以 `PalmMergeDistance` 为阈值对会话内触点做连通分量划分（广度优先）：

- 首个分量留在原会话；
- 其余分量逐个新建 `InputSession`，从原会话 `sessions.DetachPointer(session, id)` 后 `newSession.AddPointer(id, contact)`；
- 新会话以同一 `Source` 调 `StartSession(newSession, Erase(Active, source))`，随后 `CaptureAll(newSession)`。

## 6. 行为模块

### 6.1 Primary（主操作）

**自绘笔画**：

- `StartPrimaryStroke(session, touchId, canvasPoint, usesDevicePressure)`：要求 `Snapshot.AllowsMultiDraw`、非形状、非图章、非激光；读取会话指针；用 `PenAttributes.Clone()` 创建 `StrokeVisual`；有按下阶段采样时按 `pointer.PrimarySamples` 顺序写入全部点（含压力），否则以当前点与 `DefaultPressure` 起笔；`usesDevicePressure || pointer.UsesDevicePressure` 为真时 `taper = null`，否则取 `Taper.Effective(options.Taper, attributes)`；写入 `pointer.Primary.Stroke` 并立即 `Redraw`。
- `StartPrimaryOutputs(session)`：
  - 形状、图章直接返回；
  - 激光：为会话内非手掌且没有当前轨迹的指针调用 `Laser.Start`；
  - 不满足 `AllowsMultiDraw` 返回；
  - 其他：为每个非手掌且尚无笔画视觉的指针调用 `StartPrimaryStroke`。
- `ContinueMultiTouchStroke(session, e)`：把 `AppendTouchPoints` 写入对应 `StrokeVisual` 后 `Redraw`。
- `AppendTouchPoints(strokeVisual, e, upAtPreviousPosition)`：WPF 原生触摸（设备类型与 `TouchDevice` 同程序集）事件带报文点时只按顺序追加报文点；空报文追加当前点，空抬起且位置与上一事件相同时跳过当前点；其余设备按中间点、当前点顺序追加；当前点压力取 `PressureOf`；`StrokeVisual.Add` 丢弃与末点距离不超过 `0.01` 的连续重复坐标。
- `EndPrimaryPointer(session, touchId)`：取 `StrokeVisual.BuildStroke()`，非空时写入 `InkHost.Strokes`，随后 `Cleanup` 并清空 `pointer.Primary`。
- `CancelPrimaryOutput(session, touchId)`：清理 `StrokeVisual` 并清 `pointer.Primary`；`CancelMultiTouchStroke(touchId)` 先查 `sessions.Owner(touchId)`。
- `ClearMultiTouchVisuals`：遍历全部会话指针，清理活动笔画视觉并清空指针输出。

**形状**：

- `StartShape(primary, pointerId, point)` 建立 `ShapeDraft` 并显示预览；
- `UpdateShape(session, pointerId, point)` 更新终点，`ShapeEnd` 在按住 Shift 时对直线/箭头吸附角度、矩形约束为正方形；
- `CommitShape(session)` 清除草稿与预览，两点距离小于 `ShapeCommitMinDistance` 时不提交；否则用默认属性克隆、关闭 `FitToCurve` 与高亮标记，生成轮廓点集（`ShapeDrawFocus` 开启时附加椭圆与双曲线焦点单点）并写入 `Stroke`；
- `CancelShape` / `CancelShapes` 清理当前或全部形状草稿与预览。

**图章**：

- `StampAction` 为 `Clone` 或 `Paste`；`Snapshot.IsStamp` 要求非只读且 `Stamp != None`；
- `AdmitPointer` 先将 `PalmMergeDistance` 内的新触点并入最近的 `Erase` 会话；无邻近擦除会话时 `IsStampStart` 在无已武装图章会话且存在目标时启动新 `Primary` 会话；
- 图章会话在 `EnterSlots` 首次进入 `Primary(Pending)` 时置 `StampArmed = true`；
- `CanvasPreviewTouchUp` 在 `Primary` 会话抬手时执行 `primary.StampArmed && TryStamp(position)`，位置取 `e.GetTouchPoint(InkHost).Position`；
- 多指手势或迁入 `CustomPipeline` 时清 `StampArmed`（`JoinPrimaryPointer`、`EnterCustomPrimaryPipeline`、`ExitSlots`）；
- `TryStamp` 按 `Snapshot.Stamp` 调用 `StampCloneAt` / `StampPasteAt`；粘贴写入结果见 `Strokes.cs`；
- 公开 API `StampCloneAt(Point)` 以选区副本包围盒中心定位；`StampPasteAt(Point)` 以剪贴板墨迹包围盒中心定位。

**激光**：

- `LaserPen` 保存 `strokes` 列表与 `current: id -> LaserStroke` 字典；
- `Start` 创建轨迹、`Append` 追加点、`End` / `CancelActive` / `EndActive` 结束轨迹；`LaserStroke` 按存活时间 `LaserLifetime` 控制显示与过期；
- `Laser` 不写入 `InkHost.Strokes`，不参与导出、缩略图、撤销与保存。

### 6.2 Erase（擦除）

**工具擦除**：

- `EraseStroke` 与 `EraseArea` 均在 `ToolSnapshot.IsErase` 为真时进入 `Erase` 会话；
- `UsesEraserCycle` 对 `ToolErase` 要求当前模式不是 `EraseStroke`；`EraseStroke` 模式不进入自研 `Eraser` 周期；
- `IsAreaErase` 面积擦通过每会话 `Eraser` 的增量命中测试器更新笔画：命中回调 `ReplaceErasedStroke(hitStroke, e.GetPointEraseResults())`。

**单指笔画擦**：

- 仅在 `Mode == EraseStroke`、`Erase` 位置来源为 `Tool`、全局仅有一个非手掌触点时启用；多指规则由 `SessionRules` 继续分派到 `ViewTransform` 或 `Erase(Active, Palm)` 面积擦；
- `StrokeEraser` 按会话挂载在 `session.StrokeEraser`，以 `IncrementalStrokeHitTester` 沿触点轨迹命中整笔；命中后保存原 `DrawingAttributes`，把 `Color.A` 减半的副本写回笔画，笔画留在集合中；
- 抬手提交时先恢复各笔原始属性，再经 `BeginEraseRecording`、`RemoveStrokes` 记入会话擦除批次并触发一次 `OperationCompleted(Erase)`；`StrokeErasing` 可取消单笔删除；
- 离开单指资格、切换工具、`ResetTouchState`、失活或撤销重做前释放 `StrokeEraser` 并恢复原始属性；
- 单指线擦资格成立期间在视口覆盖层显示 `LineEraserMark`（独立 `PenCursor` 实例，固定 20 DIP 圆环，按触点视口坐标平移），离开资格或越出控件边界时隐藏。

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

- `BuildPalmCluster`：取 `contacts.Values` 中最后一个手掌触点为种子，加入 `erase.PalmCluster`；反复把距簇内任一成员不超过 `PalmMergeDistance` 的手掌触点加入，直到没有变化；
- `GetPalmBox(PalmCluster)`：横向按触点位置与宽度的一半、纵向只按触点位置计算轴平行并集包围盒，返回宽高，不使用触点高度；
- `diagonal = sqrt(width² + height²)`；`PalmRatio(diagonal)` 分档：`< 300` 取 `1.5`，`< 720` 取 `2.2`，`< 1000` 取 `2.85`，其余取 `3.5`；屏幕宽度超过 `PalmLargeScreenWidth`（3000 物理像素）时档位乘 `PalmLargeScreenRatio`（0.8）；
- `GetEnvelopeCircle(contacts)`：按触点顺序取最多 20 个触点，计算位置与尺寸；`Position` 取全部所选触点的位置平均为视口质心；可用尺寸（20 ~ 2000）取 `Width / 2` 为触点半径，不使用高度；不可用尺寸按半径 0；半径为质心到各触点 `Distance + 半径` 的最大值；
- `GetPalmGeometry`：`PalmCluster` 为空返回默认；用 `GetPalmBox(PalmCluster)`、`GetEnvelopeCircle(contacts)`（全部会话触点）、`TranslatePoint(center, InkHost)` 算出内容质心；`area = PalmBaseDiameter * ratio`，`envelope = radius * 2 + PalmExtra`，`raw = Clamp(Max(area, envelope), PalmMinDiameter, DiameterMax)`；`ClusterSignature = GetContactSignature(contacts)`；
- `ResolvePalmDiameter(erase, geometry)`：从 `AreaCycleStart` 起经过时间不超过 `PalmSizeAdjustDuration` 时写 `erase.FrozenPalmDiameter = geometry.RawDiameter`，否则保持已冻结值；
- `GetContactSignature(contacts)`：按 `contacts.Count`、各触点 id 与 `Kind` 计算哈希；`GetEnvelopeCircle` 与 `GetCanvasCenter` 都最多使用前 20 个触点。

**`EndEraserCycle`**：记录 `active = session.Eraser?.Active ?? false`；`SealEraseBatch(session)`、`session.Eraser?.End()`、`session.Erase?.EndAreaEraseCycle()`；`active` 为真时 `RaiseOperationCompleted(InkCanvasOperation.Erase)`。该函数不移除 `session.Eraser`，移除由 `ReleaseSessionEraser` 完成。

**橡皮拆分**：见 §5.5；`SplitEraserGroups` 只在进入 `Erase(Active)` 时按间距分组；`Erase` 会话（`Pending` 或 `Active`）阈值内的新触点按 `TryFindNearestEraserContact` 并入，`Active` 阈值外按当前工具另起或新建掌擦会话。工具擦除组合并要求各会话全部手指同时满足 `IsNearSimultaneous`，逐个落下的手指保持各自擦除会话。

### 6.3 ViewTransform（视口变换）

`ViewTransform` 仅在 `ViewTransformEnabled` 开启且手指近乎同时落下时激活，激活后独占输入：进入时结束其余会话并设为协作组，同一时刻最多一个 `ViewOwner`；新触点在并拢时并入该会话，否则忽略。`ViewTransform` 由 `ViewTransformState` 与 `Gestures.cs` 管理：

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
  - `Redraw` 把新离开尾部的点连同上一段末点画成新的 `DrawingVisual` 追加到笔画容器，已画报文视觉保持不动；
  - 湿墨笔锋的末尾点画进可复用的尾部视觉，每次重绘替换其几何；
  - `BuildStroke` 在点集非空时调用 `Taper.Apply(Stroke, dryTaper)` 并返回 `Stroke`；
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

- `Dictionary<InputSession, StrokeChanges> eraseBatches`：每个擦除会话的未封口批次；
- `InputSession? erasingSession`：由 `Eraser.Update` / `Eraser.Rebase` 在命中测试窗口调用 `owner.BeginEraseRecording(Session)` 写入，`EndEraseRecording` 清空；
- `TrackEraseChange(session, added, removed)` 通过 `GetEraseBatch(session)` 读取或新建批次；`OpenEraseBatch` 立即 `PushChange(batch)`；
- `SealEraseBatch(session)` 只移除指定会话批次；无参 `SealEraseBatch()` 清空所有会话批次；
- `Undo` / `Redo` 入口先 `SealEraseBatch()`，再以 `applyingUndoRedo` 保护重放；`SwapHistory` 用于多页历史交换。

`RaiseOperationCompleted`：`StrokeChanges` 新增且非擦除重放时发 `Stroke`；`EndEraserCycle` 中原 `Eraser.Active` 为真时发 `Erase`；擦除批次的笔画增删不单独触发 `OperationCompleted`。

### 9.3 笔画删除入口

`StrokeErasing` 事件在删除前触发，可设置 `Cancel`：

- `RemoveStrokes` 逐个触发事件，取消的保留，剩余统一 `Remove`；
- `ReplaceErasedStroke` 触发事件后 `Replace([stroke], replacement)`；
- `DeleteSelected`、`CutSelected` 与擦除命中替换共用该入口；撤销与重做重放直接改集合，不经过该事件。

## 10. 调试与扩展

- `CaptureDebugSnapshot()` 读取：`touches` 快照（id、owner 索引、Kind、Position、Size、是否合成）、`IsGestureActive`、`Snapshot` 工具、`PenInverted`、输入仲裁状态（`TouchCount`、`MouseDown`、`MouseAccepted`、`PenDown`、`PenAccepted`、`StrokeKind`、`IsStylusCaptured`）、`View`、`CanvasSize`、`ViewportSize`、笔画数、`Undo` / `Redo` 位置、笔属性与全部会话快照；
- 会话快照包含 `Position`、`Traits`、指针 ID 字符串、`Fingers` / `Palms`、`HasPrimaryVisual`、`Primary`、`Erase`（含 `PalmDebugSnapshot`）、`View`、`Selection`、`Eraser`；
- `PalmErase.Debug.cs` 只读计算 `CapturePalmDebug`，生产输入路径不调用；
- `DebugVisual` 宿主侧读取快照，按会话展示状态；
- `Automation.cs` 提供 `InkCanvasNextAutomationPeer`；`Extensibility.cs` 暴露 `DefaultStylusPointDescription`。

## 11. 关键约束与当前边界

### 11.1 当前约束

1. **位置是行为坐标**：行为规则读取 `InputSession.Position` 与对应行为状态，`SessionPosition` 由 `Primary` / `Erase` 工厂构造；
2. **触点归属唯一**：纳入触点只属于一个 `InputSession`，新增与移除只经 `SessionManager.AttachPointer` / `DetachPointer`，归属表 `owners` 与会话 `Pointers` 同步；
3. **迁移顺序**：`ExitSlots` 在旧状态释放前执行；`ReleaseBehaviorState` 在写新状态前执行；`Position` 与行为状态先写入，`EnterSlots` 后执行副作用；
4. **独占资源**：`ViewTransform` 激活时结束其余会话并独占输入与 `ViewOwner`，后续触点并拢并入该会话、否则忽略；`SelectionTransform` 占用 `SelectionOwner`；共享写 `Primary` / `Erase` 不占槽；
5. **最后会话结算**：视图与选区会话期间不补画布余量、不刷新边缘提示；最后一个会话退出时统一 `ApplyIdleMode`、`ApplyPendingRebase`、`ApplyView` 与 `UpdateEdgeHints`；
6. **捕获重入**：批量释放捕获期间 `releasingCaptures` 抑制 `LostTouchCapture` 重入；
7. **多指橡皮**：`EraserCommitted` 在任意 `Erase(Active)` 进入时置位；全部触点抬起清协作状态；进入 Active 时同会话多触点按 `PalmMergeDistance` 拆分；任意 `Erase` 会话（`Pending` 或 `Active`）阈值内的新触点先并入最近会话，`Active` 阈值外的手指交给 `StartTask` 按当前工具新建会话，阈值外的手掌另起掌擦组；
8. **手掌**：手掌触点来自真实触摸尺寸与聚类；`UsesEraserCycle` 区分 Palm 与 Tool 擦除；手掌面积直径与包络直径取大者并限制到 `[PalmMinDiameter, EraserParameters.DiameterMax]`；直径在 `PalmSizeAdjustDuration` 内调整，之后冻结；手掌簇成员签名变化时在新中心 `Rebase`；
9. **图章**：图章动作只在 `Primary` 会话抬手位置写入；`IsStampStart` 在存在目标时允许图章触点在其他会话存活时新建独立 `Primary`；多指手势、迁入 `CustomPipeline`、退出 `Primary` 时清 `StampArmed`；
10. **自绘标志**：进入自绘主操作必须经 `EnterCustomPrimaryPipeline` 设置 `primary.CustomPipeline = true`；
11. **橡皮按会话持有**：`EnsureSessionEraser` / `ReleaseSessionEraser` 管理主 `Eraser` 的 `primaryEraserOwner` 与每会话次级 `Eraser`；离开 `Erase` 或未使用擦除周期时释放；
12. **近乎同时落指**：按下记录 `DownPosition`、`DownTick`，移动维护 `MaxMove2`；`IsNearSimultaneous` 要求仅手指、按下时刻跨度不超过 `SimultaneousTouchWindow` 毫秒且每个手指 `MaxMove2` 不超过 `SimultaneousTouchMoveTolerance2`；视口变换与多指擦激活、选区转视口或擦除、工具擦除合并都要求该条件，逐个落下的手指按当前工具处理；
13. **采样点顺序**：`Pending` 主操作在按下与每次移动时按事件采样规则把采样点存入 `SessionPointer.PrimarySamples`，激活时一次性成为笔画开头；后续 Move / Up 按同一规则追加；WPF 原生触摸有报文点时只取报文点，空抬起与上一事件同位置时不补当前点；`StrokeVisual.Add` 与 `TouchSamples` 丢弃连续重复坐标；
14. **压力优先级**：`UsesDevicePressure` 要求 `Pen.UseDevicePressure` 开启且平板支持压力；存在设备压力时设备压力优先于尾部渐细，湿墨与干墨均不叠加笔锋；无设备压力时压力取 `DefaultPressure`，湿墨按 `Taper.Enabled && Taper.Wet` 渐细，干墨按 `Taper.Enabled` 渐细。

### 11.2 当前边界

- **内层宿主无原生编辑**：`InkHost` 为 `InkPresenter`，笔杆按钮擦除未接入自绘擦除输出；输入只经触摸事件流程进入状态机，笔画由 `StrokeVisual` 手动收集并提交到 `InkHost.Strokes`；
- **手写笔压力**：`CanvasPreviewStylusDown` / `MoveFrom` 读取 `StylusEventArgs` 采样点压力，经 `DevicePressure.Map` 换算后写入 `SyntheticTouchDevice`；`PenPointer` 的合成触点把压力带入采样点；不支持压力或关闭 `UseDevicePressure` 时压力固定为 `0.5`；
- **图章与多会话**：`IsStampStart` 以 `HasStampTarget` 为前提（克隆需选区、粘贴需剪贴板墨迹），目标缺失时仍按普通准入分支处理；图章仍依赖 `Primary` 会话的 `StampArmed`；
- **手掌尺寸依赖设备**：`TouchPoint.Size` 为 0 或 1×1 的设备不会判为手掌触点，行为退化为按触点数量的擦除与平移；只读模式关闭手掌分类与掌擦接管；
- **包络上限**：`GetEnvelopeCircle` 与 `GetCanvasCenter` 只统计排序后的前 20 个触点；`GetPalmBox`、`BuildPalmCluster` 与 `GetContactSignature` 遍历全部会话触点；
- **手掌簇与包络集合**：`GetPalmBox` 使用 `BuildPalmCluster` 选出的手掌簇，`GetEnvelopeCircle` 与 `GetContactSignature` 使用会话全部触点；
- **选区状态位置**：`SelectionGesture`、`SelectionDriverId`、`selectionAbs`、`selectionTotal` 等仍为画布字段，不进入独立会话状态对象；
- **历史**：每个 `InputSession` 独立持有擦除批次，`erasingSession` 为单字段并在命中测试窗口设置；
- **调试快照**：`DebugSnapshot.Sessions` 包含全部会话，`SameAs` 比较会话、触点、工具、输入、视图与计数。
