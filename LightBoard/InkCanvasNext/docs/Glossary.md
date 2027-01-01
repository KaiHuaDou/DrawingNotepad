# 术语表

本文档说明 `InkCanvasNext` 代码与文档中使用的术语。括号内为对应实现名称。

## 输入与坐标

| 术语 | 说明 |
| --- | --- |
| 控件 | `InkCanvasNext` 整体，包含视口、内层画布、选区层与覆盖层 |
| 内层画布 | `InkHost`（`InkPresenter`），保存 `Strokes` 并显示干墨；子元素 `multiTouchCanvas` 自绘湿墨并提供空白区域命中面 |
| 指针 | 一次按下序列的输入对象，以触点 ID 标识；触摸、鼠标与手写笔统一按指针处理 |
| 触点 | 从按下到抬起的一个输入点，含设备、位置、尺寸与手指/手掌分类（`TouchContact`） |
| 触点事实表 | 画布按按下顺序保存的全部在屏触点（`touches`） |
| 合成触点 | 把鼠标或手写笔上报为触摸的设备（`SyntheticTouchDevice`），尺寸固定 1×1，不参与手掌分类 |
| 手指 / 手掌 | 触点的两种分类（`TouchKind`）；手指参与数量、间距与多指判定，手掌参与擦除几何 |
| 输入仲裁 | 触摸、鼠标、手写笔的优先级判断（`InputArbiter`，触摸高于鼠标，鼠标高于手写笔） |
| 根可视坐标 | 以控件左上角为原点的坐标，触摸事件位置所在坐标系 |
| 视口坐标 | 以视口左上角为原点的坐标，视图换算与手势基线使用 |
| 内容坐标 | 内层画布坐标系，笔画点、选区包围盒与文档背景盒使用该坐标 |
| 视口 DIP / 内容 DIP | 屏幕上的设备无关像素 / 内容坐标中的设备无关像素，换算为 `视口 = 内容 × 缩放 − 偏移` |
| 视口 | 控件可见区域（`ViewportHost`），尺寸为 `ViewportSize` |
| 视图 | 缩放与两个偏移组成的值（`View`），表示内容到视口的相似变换 |
| 反转笔 | 手写笔橡皮端按下（`PenInverted`），生效模式取 `InvertedMode` |
| 笔杆按钮 | 手写笔侧键；`BarrelErase` 开启时按住它按下不落墨 |

## 会话

| 术语 | 说明 |
| --- | --- |
| 会话 | 拥有一组触点与行为状态的一次输入（`InputSession`） |
| 位置 | 会话当前的名义状态（`SessionState`）及其行为、阶段与擦除来源投影（`SessionPosition`） |
| 名义状态 | `SessionState`：`PrimaryPending`、`PrimaryActive`、`LineErasePending`、`LineEraseActive`、`AreaErasePending`、`AreaEraseActive`、`ErasePalmActive`、`View`、`Selection` |
| 行为 | 会话执行的模块：主操作 `Primary`、擦除 `Erase`、视口变换 `ViewTransform`、选区变换 `SelectionTransform` |
| 阶段 | 行为进展：`Pending`（候选）与 `Active`（激活）；由名义状态投影 |
| 擦除来源 | `EraseSource` 投影：线擦与面积擦为 `Tool`，掌擦为 `Palm` |
| 重叠许可 | `EraseState.AllowOverlap`：可重叠橡皮组标记，落指批次与掌擦归并判断使用 |
| 资源声明 | 位置需要的共享资源（`ResourceClaim`）：`View`、`Selection`、`InkWrite` |
| 独占槽 | `ViewOwner` 与 `SelectionOwner`，同一时刻最多一个会话占用视口或选区行为；`ViewTransform` 激活时结束其余非掌擦会话并独占输入 |
| 准入 | 按下时为新触点确定归属会话的动作（`AdmitPointer`）；只读触摸走 `AdmitReadOnly` |
| 落指批次 | 触点上的 `InLandingBatch` 标志，表示属于同时落指序列 |
| 落指位置分组 | 落指批次内按 `SimultaneousTouchGroupDistance` 划分的若干组，每组一个 `InputSession`；前 `SimultaneousTouchGroupIgnorePositionMaxFingers` 指忽略位置进入同一组（`TouchGrouping`） |
| 工具快照 | 纯工具记录 `ToolSnapshot`（`Mode`、`ShapeKind`、`Stamp` 及派生谓词）；会话创建时冻结在 `InputSession.Tool` |
| 只读会话 | 只读触摸建立的 `InputSession`，`ReadOnly` 为真，只能进入视口变换 |
| 独立态 / 协作态 | 每个触点各自开始任务 / 全部纳入触点共享一个手势（`CoordinationMode`） |
| 协作组 | 协作态下共享的会话（`CoordinationGroup`） |
| 近乎同时落指 | 手指按下时刻跨度不超过 `SimultaneousTouchWindow` 毫秒且最大位移不超过 `SimultaneousTouchMoveTolerance` 视口 DIP 的一组手指（`IsNearSimultaneous`） |
| 边 | 带 Id 的迁移定义（`EdgeId` / `EdgeDef`），含起点、终点与事件类别 |
| 计划 | 一次事件内收集的迁移步骤（`TransitionPlan`），由 `CommitPlan` 依序执行 `ApplyEdge` |
| 迁移 | 会话在名义状态之间切换并执行进入与退出动作（`ApplyEdge`） |
| 规则表 | 按触点事实与工具状态返回边 Id 的纯函数（`SessionRules.ResolveTick`） |
| 基线 | 手势开始时记录的触点、视图或选区状态 |
| 手势 | 一组触点从按下到全部抬起的过程 |
| 复位 | `ResetTouchState`：结束全部会话、清空触点并结束在途输出 |

## 行为

| 术语 | 说明 |
| --- | --- |
| 主操作 | `Primary` 行为，处理书写、形状、图章与激光 |
| 自绘管线 | 主操作以 `StrokeVisual` 绘制在途笔画并提交到 `Strokes` 的输出路径（`CustomPipeline`） |
| 多指书写 | 多根手指各写一条独立笔画（`MultiDraw`） |
| 湿墨 / 干墨 | 书写中的在途笔画（`StrokeVisual`）/ 提交到 `Strokes` 后的笔画 |
| 设备压力 | 手写笔采样点上报的压力；经 `DevicePressure.Map` 换算为 WPF 压力后写入采样点 |
| 笔锋 | 笔画末端按二次曲线收细的效果（`Taper`） |
| 形状草稿 | 形状绘制中的起点、终点与种类（`ShapeDraft`）；每根手指独立草稿与预览 |
| 图章 | 在抬手位置克隆选区或粘贴剪贴板的叠加动作（`StampAction`）；`SessionPointer.StampArmed` 表示该指针待落章 |
| 激光轨迹 | 由 `LaserPen` 管理的临时轨迹，按时间逐点退去，不进入墨迹集合 |
| 掌擦 | 触点尺寸超过阈值、靠近已有手掌或面积和超过阈值而记为手掌的触点激活的擦除会话（`EraseSource.Palm`），使用手掌簇面积分档直径与包络直径 |
| 多指擦 | 手指数量达到 `PalmEraseFingers`（默认 5）且近乎同时落下并满足并拢或擦除工具条件后激活的擦除；与掌擦共用 `EraseSource.Palm` 与参数，无手掌触点时按触点包络与 `EraserDiameter` 取直径 |
| 手掌簇 | 掌擦中以最后落下的手掌为种子、按 `PalmClusterDistance` 连通的触点集合（`PalmCluster`） |
| 包络圆 | 覆盖擦除组触点接触区的圆，由质心与最远接触距离构成，接触半径只取触点宽度的一半（`GetEnvelopeCircle`） |
| 面积分档直径 | 掌擦圆按手掌簇包围盒对角线落入分档后乘 `PalmBaseDiameter` 的直径，包围盒只使用触点宽度 |
| 面积擦 | 用圆形命中测试器按区域擦除（`Eraser`，模式 `EraseArea`） |
| 笔画擦 | `EraseStroke` 模式下沿轨迹命中的笔画先透明度减半，抬手删除（`StrokeEraser`） |
| 线擦圆环 | 笔画擦期间显示的 20 视口 DIP 圆环（`LineEraserMark`） |
| 橡皮组 | 按 `EraserJoinDistance` 圆距离规则划分、各自持有橡皮与撤销批次的擦除会话 |
| 擦除周期 | 单个橡皮从首次推进命中测试到结束的区间，对应一步撤销 |
| 擦除批次 | 一个会话在擦除周期内累计的笔画增删记录（`StrokeChanges`） |
| 命中测试器 | WPF 增量命中测试器（`IncrementalStrokeHitTester`、`IncrementalLassoHitTester`） |
| 视口变换 | 近乎同时落下的双指缩放平移与三指及以上平移等视图手势（`ViewTransform`） |
| 缩放锁 | 双指手势中因平移过多或指距过近而锁定缩放的状态；缩放倍数相对起点偏离超过 10% 时不因中点位移锁定（`ViewLockKind`） |
| One Euro 滤波 | 双指指距的自适应一阶低通滤波，变化越快截止频率越高（`OneEuroFilter`） |
| 软死区 | 双指指距比经对数域 `tanh` 抑制后的缩放映射，由 `SmoothZoom` 与 `SmoothLag` 控制 |
| 选区 | 当前选中的一组笔画及其轴平行包围盒 |
| 驱动指 | 单指选区手势中负责移动、缩放或旋转的手指（`SelectionDriverId`） |
| 路径手势 | 正在套索或矩形框选的手势 |
| 手柄 | 选区边框上的八个缩放手柄与旋转手柄 |
| 双指相似变换 | 两指全部落在选区内时的平移、等比缩放与旋转（`Pinch`） |
| halo | 选区沿选中笔画外沿绘制的高亮轮廓 |
| 套索 / 矩形框选 | 空白处拖动创建选区的两种方式（`SelectionDragMode`） |

## 视图、历史与渲染

| 术语 | 说明 |
| --- | --- |
| 画布扩展 | 画布向左、上、右、下增大尺寸（`CanvasGrowth`）；左/上扩展同时平移内容 |
| 内容平移 | 左/上扩展后整体移动笔画、背景、历史与激光轨迹（`ShiftContent`），并触发 `ContentShifted` |
| 补足余量 | 空闲视图或手势结束时按整屏步进扩大画布，使视口四周保留可拖动空间 |
| 边缘热区 | 视口四边按 `EdgeScroll*Threshold` 折算到内容坐标的带状区域 |
| 边缘提示 | 热区内有笔画且该侧可平移时给出的提示状态与清理动作 |
| 边缘滚动 | `ScrollEdgeClear` 用 0.18 秒过渡把热区移出笔画 |
| 历史项 | 撤销与重做栈中的一条记录：`StrokeChanges`、`TransformChanges` 或 `AttributeChanges` |
| 历史快照 | 多页切换时交换的整份历史与指针位置（`HistorySnapshot`） |
| 重放 | 撤销或重做对历史项的施加，重放期间不记录新历史与完成通知 |
| 图层 | 根网格下的视口宿主、笔迹层、选区层、形状预览层、橡皮层、光标层与激光层 |
| 自绘视觉 | `VisualCanvas` 持有的 `DrawingVisual`；`StrokeVisual` 用它分段绘制在途笔画 |
| 采样点 | 自绘笔画按触摸事件顺序收集的位置与压力点（`TouchSamples`）；连续重复坐标只保留一个 |
| 调试快照 | 一次读取全部触点、会话、工具与视图状态的只读数据（`DebugSnapshot`） |
