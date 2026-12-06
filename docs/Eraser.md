# 面积擦

面积擦按橡皮圆扫过的区域擦除笔画，替代 `InkCanvasEditingMode.EraseByPoint`。触摸与鼠标走这条路径；手写笔在面积擦工具下经合成触点进入，按笔擦走原生擦除。两类擦除共用同一套命中与撤销记账。

## 反馈圆

- 外观：半透明白色填充加 2 DIP 深色描边，位于 `EraserOverlayCanvas`，不随画布缩放
- 直径：普通擦除取 `InkCanvasNext.EraserDiameter`（默认 `EraserParameters.DiameterDefault`，75 视口 DIP）；掌擦按手掌簇计算，见 §尺寸
- 文本：`EraserLabel` 非空时在圆内显示，宿主用它写自动回退剩余次数
- 隐藏：抬手、切换工具、翻页、窗口失活都立即隐藏并停止擦除

## 激活

面积擦跟随两个来源：

| 来源 | 状态 |
| --- | --- |
| 橡皮工具（`EraseArea`） | `EvalDraw`、`Draw` 持续擦除，`EvalDraw` 下显示橡皮圈，落指即擦，不要求越过起笔位移阈值 |
| 触点数量达到掌擦阈值 | `Eraser`，直径随触点包络或手掌簇变化 |

`Eraser` 中面积周期由手掌集合驱动：落掌切到面积几何，抬掌即结束；本次用过手掌后剩余手指不续擦。没有手掌时按触点包络擦除。

## 尺寸

| 场景 | 直径 |
| --- | --- |
| 普通擦除 | `EraserDiameter` |
| 手指数掌擦 | 触点包络直径 + `EraserParameters.PalmExtra` |
| 面积掌擦 | 面积直径与包络直径取较大者，夹在 `PalmMinDiameter` 与 `DiameterMax` 之间 |

面积直径取 `PalmBaseDiameter` 按手掌簇包围盒对角线分档放大；屏幕宽度超过 3000 时档位乘 0.8。直径在擦除开始后的 `PalmSizeAdjustDuration` 内随手掌调整，此后固定；手掌簇组成变化时在新中心重建命中测试器并重开调整窗口。

直径按视口 DIP 记账，命中测试按内容 DIP（直径 ÷ 缩放），逻辑直径不低于 `MinLogicalDiameter`。逻辑直径变化超过 `RebuildThreshold` 时重建命中测试器。

## 擦除与撤销

- 一次触摸周期内的擦除记为一步撤销：第一次命中时开批次，周期结束封口
- 手写笔原生擦除走同一条批次，一次落笔封口一次
- 周期内的清空、粘贴等改动各自成项，次序与调用先后一致
- 撤销与重做按笔画增删重放，不经过 `StrokeErasing`

## 手掌

- 触点尺寸在 20 ~ 2000 视口 DIP 内才参与判定；长边大于 `PalmMinWidth`、短边大于 `PalmMinHeight` 的触点记为手掌
- 离已有手掌触点不超过 `PalmMergeDistance` 的触点同样记为手掌；碎片面积和超过 `PalmMinWidth × PalmMinHeight` 时一并记为手掌
- 手掌触点不计入手指数、指距与多指书写，只参与擦除几何
- 只读或激光笔时不接管
