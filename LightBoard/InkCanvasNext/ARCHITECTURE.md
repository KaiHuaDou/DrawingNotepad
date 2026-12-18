# InkCanvasNext 内部架构

> 范围：`LightBoard/InkCanvasNext` 控件内部架构；不涉及宿主窗口、工具栏、页面与导出。
> 目标：说明输入、会话、状态机、行为、视图、渲染、历史的职责边界与协作方式。

## 1. 总览

`InkCanvasNext` 是一个 WPF 墨迹画布控件，采用**三层混合架构**：

1. **输入事实层**：把 Mouse / Stylus / Touch 事件统一成触点事实与输入仲裁；Palm 是对真实 Touch 触点的分类属性。
2. **会话状态机层**：用 `InputSession` + `SessionPosition` 描述多会话行为（主操作、擦除、视口、选区），负责准入、迁移、资源约束与多会话并存。
3. **行为渲染层**：Primary / Erase / ViewTransform / SelectionTransform 各自实现业务与输出，最终落到原生 `InkCanvas` 墨迹管线或自绘 `DrawingVisual`/`VisualCanvas` 图层。

````text
WPF Preview Events
  ├─ Mouse   ──┐
  ├─ Stylus  ──┼─ InputArbiter（优先级仲裁）
  └─ Touch   ──┘
        │
        ├─ 原生工具（Ink / EraseByStroke）──> InkCanvas 原生管线
        │
        └─ 自定义工具 / 手势
              └─ SyntheticTouchDevice / 真实 Touch
                    └─ touches 事实表
                          └─ AdmitPointer
                                └─ sessions（SessionManager）
                                      └─ UpdateSessions / Rules
                                            └─ Transition（ExitSlots / EnterSlots）
                                                  └─ Behaviors
                                                        ├─ Primary
                                                        ├─ Erase
                                                        ├─ ViewTransform
                                                        └─ SelectionTransform
                                                              └─ StrokeCollection / 自绘图层 / 视图
````

---

## 2. 目录与文件职责

| 目录 / 文件 | 职责 |
| --- | --- |
| `InkCanvasNext.xaml` / `.xaml.cs` | 控件外层视觉树、内部 `TaperInkCanvas` 创建、Preview 事件订阅、工具模式到 `EditingMode` 的映射、文档背景页 |
| `InkCanvasNext.Properties.cs` | 依赖属性与公开属性 |
| `Core/Session.cs` | `SessionPosition`、`InputSession`、`SessionPointer`、各行为状态对象（`PrimaryState` / `EraseState` / `ViewTransformState`）等会话模型基础类型 |
| `Core/SessionManager.cs` | 会话集合与指针归属索引、资源 Claim、独占冲突判断、查询 API |
| `Core/SessionArbiter.cs` | 会话总入口：`UpdateSessions` / `UpdateSession` / `ApplyTarget` / `FlushCurrent` / `DispatchMove`、`OnExternalViewChanged`、`Session` 兼容读取 |
| `Core/SessionArbiter.Admission.cs` | 指针准入：`AdmitPointer` / `AdmitPalm` / `AdmitFinger`、Down 后路由 `RoutePointerDown` |
| `Core/SessionArbiter.Rules.cs` | 纯函数迁移规则表：`ReconcilePending` / `ReconcilePrimary` / `ReconcileErase` / `ReconcileView` / `ReconcileSelection` |
| `Core/SessionArbiter.Transitions.cs` | 会话迁移副作用：`StartSession` / `Transition` / `ExitSlots` / `EnterSlots` / `MergeIntoPalmErase` / `HandOffNativePrimarySessions` / `JoinPrimaryPointer` |
| `Core/Traits.cs` | `ToolSnapshot`、`SessionTraits`、`HandlesEvent`、`UsesEraserCycle`、编辑模式覆盖等由工具/会话位置推导的元数据 |
| `Core/EditingMode.cs` | `PenInverted`、`ActiveEditingMode` 与反转笔的 `EditingModeInverted` 映射 |
| `Core/Touches.cs` | 触点集合上的纯函数：计数、抓主触点、包络、最大距离、捏合点、画布坐标质心等 |
| `Core/DrawingAttributesNext.cs` | 工具配置（模式、形状、图章、颜色、宽度等）与 `InkCanvas` 默认绘制属性同步 |
| `Core/DebugSnapshot.cs` | 调试快照：一次读取全部会话、指针归属、工具与画布状态 |
| `Core/Options.cs` / `Parameters.cs` | 阈值、手势参数、橡皮/笔/笔锋参数 |
| `Input/InputArbiter.cs` | 输入优先级仲裁（Touch > Mouse > Stylus）与渲染线程过滤 |
| `Input/Mouse.cs` | 鼠标 Preview 事件、滚轮、合成鼠标触点入口 |
| `Input/Pen.cs` | 手写笔 Preview 事件、反向笔/捕获/悬浮光标、合成笔触点入口 |
| `Input/PenBarrel.cs` | 笔杆按钮、笔杆擦除、原生擦除令牌 |
| `Input/SyntheticTouch.cs` | `SyntheticTouchDevice`：把 Mouse / Pen 上报为触摸事件 |
| `Input/Devices.cs` / `Devices.Tracking.cs` | 触摸 Preview 事件、`touches` / `touchStarts` 事实表、捕获、触点上/下/移动跟踪 |
| `Input/DevicePressure.cs` | Stylus 插件：设备压力改写与过滤 |
| `Input/PenCursor.cs` / `PenCursorHost.cs` | 笔悬浮光标 |
| `Behaviors/Primary/*` | 主操作：`EnterCustomPrimaryPipeline` 自绘管线入口、多指 `StrokeVisual` 输出、形状、图章、激光笔 |
| `Behaviors/Erase/*` | 橡皮：命中测试器与反馈、掌擦几何/生命周期、按笔擦除替换、调试快照 |
| `Behaviors/ViewTransform/Gestures.cs` | 视口平移/缩放基线、缩放锁、`ViewTransformState` 操作 |
| `Behaviors/Selection/*` | 自研选区控制器、可视化、套索/矩形/平移/缩放/旋转/捏合、命令与提交 |
| `View/ViewState.cs` / `View.cs` | 视口快照、缩放/偏移夹紧、画布预取、外部视图写入基线重建 |
| `View/CanvasGrowth.cs` / `EdgeScroll.cs` / `EdgeHint.cs` | 画布扩容与内容平移补偿、边缘滚动、边缘提示 |
| `Rendering/TaperInkCanvas.cs` | `InkCanvas` 子类：渲染器切换、原生笔画提交、笔锋收笔改写、压力插件安装 |
| `Rendering/TaperDynamicRenderer.cs` | 自绘实时湿墨渲染器（笔锋尾部/增量绘制） |
| `Rendering/FilteredDynamicRenderer.cs` | 原生 `DynamicRenderer` 的输入过滤包装 |
| `Rendering/StrokeVisual.cs` / `VisualCanvas` | 自绘活动笔画与图层容器（多指书写与选区覆盖共用） |
| `Rendering/Taper.cs` | 收笔后对笔画末端压力的笔锋改写 |
| `History/UndoRedo*.cs` | StrokesChanged 变化归并、撤销/重做栈、擦除批次、属性变化 |
| `Strokes.cs` / `Operations.cs` / `Commands.cs` | 笔画操作、操作完成事件、命令绑定 |
| `Extensibility.cs` / `Automation.cs` | 对外扩展属性、自动化接口 |
| `DebugVisual` 相关（宿主侧） | 读取 `DebugSnapshot` 的调试浮层 |

---

## 3. 输入层架构

### 3.1 四种输入的关系

- **Mouse**：`InputKind.Mouse`。真实鼠标与设备号为 0 的笔事件共用。原生工具下放行给 InkCanvas；自定义工具下经 `MousePointer`（`SyntheticTouchDevice`）进入触摸状态机。
- **Stylus**：`InputKind.Stylus`。原生工具下放行给 InkCanvas；自定义工具 / 面积擦 / 激光 / 反向笔面积擦下经 `PenPointer` 进入触摸状态机。另有悬浮光标、笔杆按钮、原生擦除令牌等独立路径。
- **Touch**：`InputKind.Touch`。始终进入自定义触摸跟踪与会话状态机；原生工具下由 InkCanvas 管线落墨，状态机同时观察并判定手势。
- **Palm**：不是 WPF 事件类型也不是 `InputKind`，而是真实 Touch 触点的 `TouchKind.Palm` 分类。合成触点尺寸固定为 1×1，明确排除在手掌判定之外。

### 3.2 InputArbiter 优先级

`InputArbiter` 统一维护：

- 触摸优先级最高，其次鼠标，最后手写笔；
- 被拒绝的输入仍保留按下状态直到抬起，避免半途被吞；
- 渲染线程通过 `Allows(KindOf(rawStylusInput))` 过滤低优先级输入，防止被拒绝的输入进入湿墨；
- 通过平板设备表区分触摸平板与真实笔设备（处理触摸被提升为 Stylus 报文的情况）。

事件入口在 `Pen.cs` 中先通过 `InputArbiter.KindOf(device)` 分流：触摸类型提前返回，鼠标类型转入 `BeginMouseContact`，只有真实笔进入 Stylus 逻辑。

### 3.3 合成触点

`SyntheticTouchDevice` 继承 WPF `TouchDevice`，提供固定设备号 `MouseId` / `PenId`，把 `Down/Move/Up` 上报为标准触摸事件。这样 Mouse / Stylus 在自定义工具下与真实 Touch 共用：

- `CanvasPreviewTouchDown/Move/Up`
- `TrackTouchDown/TrackTouchUp`
- `AdmitPointer`
- `SessionManager`
- 行为与渲染管线

真实 Touch 与合成触点通过 `e.TouchDevice is SyntheticTouchDevice` 做旁路区分：合成触点不进入 `InputArbiter` 的 Touch 计数、不做 Palm 分类、不进入 `touches` 的触摸优先级计数。

### 3.4 输入事实表

`Devices.cs` / `Devices.Tracking.cs` 维护：

- `touches`：`OrderedDictionary<int, TouchContact>`，按触点落下顺序保存物理触点事实（设备、根可视坐标、尺寸、Finger/Palm）；
- `touchStarts`：手指起点，用于位移阈值判断；
- `releasingCaptures`：释放捕获期间抑制 `LostTouchCapture` 递归处理。

每个 `InputSession` 还持有自己的 `Contacts`（触点快照）与 `Pointers`（指针与自绘输出）。两者在输入层通过同步操作保持一致：附着/脱离统一走 `SessionManager.AttachPointer/DetachPointer`。

---

## 4. 会话模型

### 4.1 SessionPosition

`SessionPosition` 是值类型位置：

- `Kind`：`Primary / Erase / ViewTransform / SelectionTransform`
- `Phase`：`Pending / Active`
- `Source`：仅 `Erase` 时非空（`Tool / Palm`）
- 派生属性：`IsPalmErase`、`IsToolErase`、`AreaEraseHost`、`Claim`

位置只通过工厂方法创建：`Primary(phase)`、`Erase(phase, source)`、`ViewActive`、`SelectionActive`。

### 4.2 InputSession

`InputSession` 代表一次连续接触序列/一个行为会话，持有：

| 成员 | 说明 |
| --- | --- |
| `Position` | 当前会话位置 |
| `Kind` / `Phase` | `Position` 派生（兼容旧读取与测试） |
| `Contacts` | 会话拥有的触点快照 |
| `Pointers` | 会话拥有的指针及自绘输出（`SessionPointer.Primary`） |
| `Primary` | `PrimaryState`：`CustomPipeline`、`StampArmed`、`Shape` |
| `Erase` | `EraseState`：掌擦簇、面积擦周期、冻结直径 |
| `View` | `ViewTransformState`：平移/缩放基线、位移累计、缩放锁 |
| `Eraser` | 会话独占的橡皮反馈/命中测试器 |
| `Traits` / `BlocksNativeInput` / `OverridesEditing` / `AreaEraseHost` | 由会话位置与行为状态派生的元数据 |
| `HasPrimaryVisual`、`TryGetPointer`、`SnapshotPointerIds` 等 | 指针与输出查询 |
| `BeginPalmEraseLifetime` / `ResetPalmEraseLifetime` / `ResetPalmState` | 掌擦生命周期 |

### 4.3 SessionManager

`SessionManager` 负责：

- 按创建顺序保存会话（`All`），最早会话 `Oldest` 用于兼容读取与调试；
- 指针归属索引 `owners: id -> InputSession`；
- `AttachPointer` / `DetachPointer`：一次同步 `InputSession.Pointers` 与归属索引；
- 查询：`FindOwner(id)`、`FindByKind(kind)`、`FindPalmErase()`、`FindPalmOnlySession()`、`Has(kind)`；
- 资源规则：`View / Selection` 独占，`Primary / Erase` 共享 `InkWrite` 可并存；
- `HasExclusiveConflict(requesting, targetPosition)`：根据 `SessionPosition.Claim` 判定同 Claim 独占冲突。

### 4.4 多会话与资源规则

- `ViewTransform` 与 `SelectionTransform` 是独占资源：同一时刻只允许一个同 Claim 会话存在。
- `Primary` 与 `Erase` 属于共享 `InkWrite`，可以并存：
  - 主操作进行中落掌会开启独立掌擦会话；
  - 已有擦除会话会吸收后续手指（保持单擦除会话与剩余手指续擦语义）；
- 掌擦会话全局唯一：其他会话迁入 PalmErase 时，若已有掌擦会话，通过 `MergeIntoPalmErase` 把触点并入已有掌擦会话并结束当前会话。
- 每个擦除会话拥有自己的 `Eraser` 命中测试器与反馈节点；第一个擦除会话复用控件构造时创建的 primary eraser，其余会话动态创建共享样式的 secondary eraser。

---

## 5. 状态机与迁移

### 5.1 输入 Down 流程

```text
PreviewTouchDown
  ├─ FlushSelectionFrame
  ├─ ShouldTreatAsPalm（真实 Touch 才判定，可触发 TryClusterToPalm / MarkTouchAsPalm）
  ├─ InputArbiter.Begin(Touch) / CancelLower
  ├─ TrackTouchDown（写入 touches / touchStarts）
  ├─ AdmitPointer
  │    ├─ AdmitPalm：选区内落掌 / 已有掌擦 / 已有擦除 / 仅掌碎片会话 / 新建独立掌擦会话
  │    └─ AdmitFinger：视口 / 选区 / 主操作 / 擦除 / 新建会话（按工具选择初始位置）
  ├─ UpdateSessions
  ├─ RoutePointerDown（捕获、Pending 形状/激光启动、Active 主操作加入）
  └─ UpdateAreaErasers
```

### 5.2 UpdateSessions / UpdateSession

`UpdateSessions` 对快照中的每个在册会话调用 `UpdateSession(session)`：

1. 会话无触点：`Transition(session, null)` 结束会话；
2. 检查 `IsPalmTakeover`（手掌接管规则集中在此）；
3. 计算触点几何量：`d2`（最大间距）、`x2`（首指位移）、工具快照、是否能进入 MultiDraw、Palm 条件、选区分类；
4. 按会话当前 `Kind` 调规则表得到目标 `SessionPosition?`；
5. `ApplyTarget`：
   - target 为 null → 结束会话；
   - 位置相同 → 无操作；
   - 独占冲突 → 放弃迁移；
   - 目标为 PalmErase 且已有掌擦会话 → 合并；
   - 否则 `Transition`。

### 5.3 规则表（纯函数）

`SessionArbiter.Rules.cs` 中的规则不读写画布状态，只依赖传入参数：

- `ReconcilePending(kind, count, d2, l2, c2, x2, palm, canEnterMultiDraw, ...)`
- `ReconcilePrimary(state, ...)`
- `ReconcileErase(state, ...)`
- `ReconcileView(count)`
- `ReconcileSelection(...)`

### 5.4 Admission 策略

- 选区、视口会话独占并优先吸收新手指；
- 已有主操作会话吸收新手指（可进入 MultiDraw）；
- 已有擦除会话（含掌擦）吸收后续手指：
  - 保持单擦除会话与剩余手指续擦语义；
  - 主操作先起、手掌后落时由 `AdmitPalm` 另开独立掌擦会话实现并存；
- 没有匹配会话时按当前工具新建：
  - Select → `SelectionActive`
  - Erase → `Erase(Pending, Tool)`
  - 其他 → `Primary(Pending)`
- 碎片聚类把既有会话手指转成手掌后，`AdmitPalm` 会优先并入该仅掌会话。

### 5.5 Transition / ExitSlots / EnterSlots

一次迁移的固定顺序：

1. `var from = session.Position`，计算 `wasOverride`、`multiEntry`；
2. `ExitSlots(session, target, multiEntry)`：执行离开副作用的时机：
   - 自绘主操作（`CustomPipeline`）结束多指输出；
   - 选区结束手势（路径类先清除套索）；
   - 擦除周期结束；
   - PalmErase 重置生命周期；
   - 目标为 null 时释放捕获；
   - 主操作离开形状/激光/图章清理；
3. 创建/复用目标行为状态；
4. 不同行为时 `ReleaseBehaviorState(session, from.Kind)`（释放旧 Eraser 等）；
5. **先写入新的 `Position` 与行为状态**：`session.Position/Primary/Erase/View = ...`；
6. `EnterSlots(from, target, ..., session, primary, erase, view)`：
   - Pending 预捕获；
   - Selection：清湿墨、捕获、开始选区手势；
   - View：移交原生主操作会话、释放、`EditingMode=None`、清湿墨、捕获、补余量、初始化基线；
   - Erase Palm：提交原生笔画、移交其他原生主操作、开启掌擦生命周期、释放/捕获；
   - Primary Active multiEntry / activation：`EnterCustomPrimaryPipeline`；
7. 若旧会话覆盖编辑模式且迁移后不再覆盖、且没有其他覆盖会话，恢复当前工具编辑模式。

`StartSession` 对新建会话同样先写入 `Position` 与状态，再加入 `SessionManager` 并执行 `EnterSlots(null, ...)`。

### 5.6 原生管线与自绘管线移交

- `EnterCustomPrimaryPipeline(session, primary, from)` 是统一的“进入自绘主操作管线”原语：
  - `HandOffDrawingStroke(from, continues: true)` 提交原生湿墨；
  - `ReleaseAll` / `EditingMode=None` / `ClearWet` / `CaptureAll`；
  - `StartPrimaryOutputs(session)` 为会话内所有手指启动 `StrokeVisual` 或激光；
  - `primary.CustomPipeline = true`；
  - 图章模式清除 `StampArmed`。
- `HandOffNativePrimarySessions(excluding)`：当新会话要把 `EditingMode` 压为 None 时，先将仍在原生管线中的其他 Active Primary 会话通过 `EnterCustomPrimaryPipeline` 移交，避免原生湿墨被丢弃。
- `MergeIntoPalmErase(source, target)`：结束 source（执行正常退出副作用）后把其触点并入 target，重新捕获设备，后续由 target 的掌擦几何处理。

### 5.7 移动与提交

- `CanvasPreviewTouchMove`：更新 `touches` 与 owner `Contacts`；Palm 或 Pending 会话触发 `UpdateSessions`/`UpdateSession`；其余通过 `DispatchMove(owner, e)` 分发到对应行为。
- `DispatchMove`：
  - Primary：形状/激光更新；Pending 时 `UpdateSession`；Active 时 `ContinueMultiTouchStroke`；
  - Erase：Pending 时 `UpdateSession`；
  - View：`UpdateViewTransform`；
  - Selection：`UpdateSelectionTouch`。
- `CanvasPreviewTouchUp`：结算选区合并帧；形状提交；图章、激光结束；`EndPrimaryPointer`；`RemoveDevice` → `TrackTouchUp` → `UpdateSessions`；`UpdateAreaErasers`。
- `FlushCurrent`：把当前所有会话在途输出提交为完整单元（主要在主落掌前调用）。

---

## 6. 行为模块

### 6.1 Primary（主操作）

- 单指原生墨迹：由 `InkCanvas`（`EditingMode=Ink`）负责湿墨与干墨；
- 多指/移交自绘：`EnterCustomPrimaryPipeline` 后使用 `StrokeVisual` + `VisualCanvas`，多指输出在 `MultiTouchFrame` 按帧重绘；
- 图章：Pending/Active 下按 `StampArmed` 在抬手位置执行 Clone/Paste；
- 形状：`ShapeDraft` + `ShapePreviewPolyline`，提交时生成轮廓 `Stroke`；
- 激光：`LaserPen` 独立管理轨迹、生命周期与帧过期。

### 6.2 Erase（擦除）

- **工具擦除**：
  - `EraseStroke` 走原生 `InkCanvasEditingMode.EraseByStroke`（含反向笔/笔杆擦除）；
  - `EraseArea` 走自研 `Eraser` 增量命中测试器，面积擦宿主为 Primary / ToolErase。
- **掌擦**：
  - 真实 Touch 触点尺寸/聚类分类为 Palm；
  - `EraseState` 保存手掌簇、面积周期、冻结直径；
  - `PalmErase.cs` 负责 `ShouldTreatAsPalm`、`TryClusterToPalm`、`MarkTouchAsPalm`、`BuildPalmCluster`、`GetPalmGeometry`、接管判定 `IsPalmTakeover`；
  - 面积直径与包络直径取大者，受最小直径/橡皮上限约束，并在调整窗口后冻结；
  - 每会话 `Eraser` 持有独立的 incremental stroke hit tester 与反馈节点；多擦除会话时 primary eraser 由首个会话持有，其余创建 secondary eraser。

### 6.3 ViewTransform（视口变换）

- `ViewTransformState` 保存：`PanPoint0`、`PanZoomAnchor`、`InitialScale`、`PinchDistance0`、`PanDisplacement`、`LockKind`；
- `Gestures.cs` 根据主触点计算平移/两指缩放；
- `ViewLockKind` 控制缩放锁；
- 外部视图写入（`CurrentView`/`PanViewport`）后通过 `OnExternalViewChanged` 通知所有视口与选区会话重建基线。

### 6.4 SelectionTransform（选区变换）

- `SelectionController` + `SelectionVisual` 为自研选区实现，不依赖 InkCanvas 内置选择；
- `SelectionInput` 管理手势状态、驱动指、起点、套索/矩形轨迹；
- `SelectionPinch` 管理双指相似变换（缩放/旋转/平移）；
- `SelectionTransform` 管理绝对变换矩阵、句柄命中、选区覆盖绘制与提交；
- 手势状态当前仍保存在画布侧字段，不以独立 `SelectionState` 挂在会话上。

---

## 7. 视图、坐标与画布

### 7.1 坐标体系

- **屏幕/根可视坐标**：`TouchPoint.Position`、鼠标/笔 `GetPosition(this)`；
- **内容坐标**：`CanvasGrid` 内坐标（含 `CanvasScale` 缩放），`InnerCanvas` 的 Stroke 坐标与选区包围盒均在此坐标系；
- **视口坐标**：视口左上角为原点的屏幕内坐标，用于 `View` 与手势基线；
- 视图由 `View(Scale, OffsetX, OffsetY)` 描述，通过 `CanvasScale` + `CanvasTranslate` 呈现。

### 7.2 画布增长与边缘滚动

- `CanvasGrowth` 负责按笔画边界扩展 `InnerCanvas`/`CanvasGrid` 尺寸，并在内容平移时对可视内容与选区/历史做坐标补偿；
- `EdgeScroll` 处理边缘自动滚动；
- `EdgeHint` 基于当前视口与笔画边界提示边缘方向；
- 手势期间不补余量、不刷新提示，所有会话结束/空闲时统一结算 `ApplyPendingRebase`、`ApplyView` 与 `UpdateEdgeHints`。

---

## 8. 渲染层

### 8.1 视觉树层次

- `InkCanvasNext`（UserControl）
  - ViewportHost / TranslateHost / CanvasGrid
    - DocumentHost（背景页）
    - InnerCanvas（`TaperInkCanvas`，`Panel.ZIndex=36`）
      - 内部 `InkPresenter` 渲染干墨
      - `multiTouchCanvas`（多指自绘输出层）
    - SelectionLayer（`Panel.ZIndex=37`）
    - ShapePreviewLayer（`Panel.ZIndex=38`）
  - EraserLayer（`VisualCanvas`，ZIndex=1，擦除反馈圆/标签的 `DrawingVisual`）
  - PenCursorLayer（ZIndex=64，悬浮笔光标）

### 8.2 湿墨与干墨

- 原生湿墨：
  - 默认 `FilteredDynamicRenderer`（包装 `DynamicRenderer`，受 `InputArbiter.Allows` 过滤）；
  - 笔锋开启且满足条件时切换为 `TaperDynamicRenderer`（自绘笔锋尾部视觉，支持压力/尾部增量绘制）；
  - `TaperInkCanvas.OnStrokeCollected` 收笔后应用 `Taper.Apply` 并清理尾部视觉。
- 自绘湿墨：
  - `StrokeVisual`：多指主操作/选区覆盖共用，按活动段冻结窗口分段绘制，高亮笔整笔重绘避免半透明叠色；
  - 帧驱动：`MultiTouchFrame` 合并一帧内触点变化，按需重绘，无活动视觉时解除 `CompositionTarget.Rendering` 订阅。

### 8.3 输入过滤与压力

- `DevicePressureStylusPlugIn` 位于 `StylusPlugIns[0]`，保证压力在实时渲染器之前改写；
- `TaperInkCanvas.PressurePluginFirst` 可用于断言插件顺序；
- 只有确认属于手写笔的平板设备才改写压力，触摸设备不应用笔压曲线，避免触摸宽度减半。

---

## 9. 历史与撤销

- `UndoRedo` 监听 `StrokesChanged`，在一次同步操作范围内归并增删：
  - `StrokeChanges`：一组新增/移除笔画，同批次先增后删互相抵消；
  - `TransformChanges`：整段选区变换作为单个撤销单元；
  - 属性变化：`UndoRedo.Attribute.cs`；
- 擦除批次：
  - `Eraser.Recording` 标记命中测试窗口，擦除产生的增删属于擦除批次，不单独拆成撤销项；
  - `EraserRecording` 聚合所有会话擦除器的状态，多擦除会话下也能正确归并；
  - 擦除周期结束触发 `InkCanvasOperation.Erase`。
- 内容整体平移时通过 `IHistoryChange.Translate` 修正带绝对锚点的记录。

---

## 10. 关键不变量与维护约定

1. **会话位置是唯一行为坐标**：行为判断优先读 `InputSession.Position` / 行为状态，不再依赖画布上散落的旧字段。
2. **迁移顺序**：
   - `ExitSlots` 必须在旧状态被释放前执行；
   - `ReleaseBehaviorState` 在新状态写入前执行；
   - 新 `Position` 与行为状态必须在 `EnterSlots` 之前写入，保证 Hook 看到一致状态。
3. **最后会话结算**：多会话期间不补画布余量、不刷新边缘提示；最后一个会话结束时统一执行 `ApplyModeToEditing`、`ApplyPendingRebase`、`ApplyView`、`UpdateEdgeHints`。
4. **编辑模式覆盖**：由 `InputSession.OverridesEditing` 统一判定；旧会话退出且无其他覆盖会话时恢复当前工具模式；`ApplyModeToEditing(..., cancelShapes: false)` 保护剩余会话形状。
5. **自绘管线标志**：所有进入自绘主操作输出的路径必须经过 `EnterCustomPrimaryPipeline`，统一设置 `primary.CustomPipeline = true`；不要在别处直接调用 `StartPrimaryOutputs` 后忘记置位。
6. **掌擦会话唯一**：迁入 PalmErase 时若已有掌擦会话必须合并；`FindPalmErase` 的调用方默认最多一个掌擦会话。
7. **指针归属同步**：新增/移除会话触点只走 `SessionManager.AttachPointer` / `DetachPointer`，不要在 `InputSession.Pointers` 与 `owners` 两处分别手工修改。
8. **捕获释放重入**：释放捕获期间通过 `releasingCaptures` 抑制 `LostTouchCapture` 递归；手势迁移中的 `CaptureAll/ReleaseAll` 必须成对且只针对会话触点。
9. **会话空集合保护**：选区触点查询在没有选中会话时使用共享空集合，不回退到全局 `touches`，避免跨会话读错触点。
10. **橡皮按会话持有**：擦除会话退出、迁移或重置时必须通过 `ReleaseSessionEraser` 回收反馈节点/命中测试器；`StartSession` 不预先创建 Eraser，由 `UpdateAreaEraser` 按需创建。

---

## 11. 已知边界与演进方向

- **双轨管线**：`Ink` / `EraseStroke` 仍依赖 `InkCanvas` 原生行为，自定义工具依赖自研 Session 状态机；跨轨移交由 `EnterCustomPrimaryPipeline` / `HandOffNativePrimarySessions` 补偿。后续若继续扩展多会话并行、统一输入模型，需要考虑自研收集层或迁移 `InkPresenter`。
- **Palm 仍属于 Touch 分类**：依赖触点尺寸/聚类启发式，设备不报告尺寸时退化为手指数通道。
- **选区手势状态仍在画布字段**：`SelectionGesture`、`SelectionDriverId` 等尚未进入独立会话状态对象。
- **`Session` 兼容属性**：返回最早创建的会话，仅用于旧测试与调试展示；新逻辑应使用 `SessionManager` 的显式查询。
- **调试展示**：`DebugVisual` 读取 `DebugSnapshot`，按会话展示位置、特征、指针与行为状态。
