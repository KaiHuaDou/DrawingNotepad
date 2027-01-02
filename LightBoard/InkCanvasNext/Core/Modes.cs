namespace InkCanvasNext;

/// <summary>
/// 画布编辑工具模式
/// </summary>
public enum InkCanvasNextMode
{
    /// <summary>
    /// 使用默认笔触绘制墨迹
    /// </summary>
    Ink,
    /// <summary>
    /// 按笔画擦除墨迹
    /// </summary>
    EraseStroke,
    /// <summary>
    /// 按区域擦除墨迹
    /// </summary>
    EraseArea,
    /// <summary>
    /// 选择墨迹笔画
    /// </summary>
    Select,
    /// <summary>
    /// 绘制形状，种类由 <see cref="ShapeKind"/> 决定
    /// </summary>
    Shape,
    /// <summary>
    /// 播放激光笔轨迹，不写入墨迹集合
    /// </summary>
    Laser
}

/// <summary>
/// 形状种类；起点与终点的含义由各自几何决定
/// </summary>
public enum ShapeKind
{
    /// <summary>
    /// 线段，起点到终点
    /// </summary>
    Segment,
    /// <summary>
    /// 射线，起点为端点，沿起点到终点方向延伸
    /// </summary>
    Ray,
    /// <summary>
    /// 过起终两点的直线，绘制总长取 <see cref="InkCanvasNextOptions.LineScreenLength"/>
    /// </summary>
    Line,
    /// <summary>
    /// 起点为尾，终点为头
    /// </summary>
    Arrow,
    /// <summary>
    /// 起点与终点为对角点
    /// </summary>
    Rectangle,
    /// <summary>
    /// 起点为圆心，终点决定半径
    /// </summary>
    Circle,
    /// <summary>
    /// 起点到终点按固定段长分段的虚线，提交为多段实线笔画
    /// </summary>
    DashedLine,
    /// <summary>
    /// 平面直角坐标系；起点为原点，水平与竖直半轴长取终点位移的绝对值，正方向带箭头
    /// </summary>
    CoordinateSystem,
    /// <summary>
    /// 椭圆；起点为中心，终点相对起点的水平与竖直位移绝对值为两个半轴长
    /// </summary>
    Ellipse,
    /// <summary>
    /// 横向双曲线的左右两支；起点为中心，终点相对起点的水平与竖直位移绝对值为实半轴与虚半轴
    /// </summary>
    Hyperbola,
    /// <summary>
    /// 抛物线；起点为顶点，终点为焦点，轴沿顶点到焦点方向
    /// </summary>
    Parabola,
    /// <summary>
    /// 圆锥轮廓；起点为顶点，终点为右母线与底面的交点，底面圆心在起点正下方
    /// </summary>
    Cone,
    /// <summary>
    /// 圆柱轮廓；起点为上底面圆心，终点为右母线与下底面的交点
    /// </summary>
    Cylinder,
    /// <summary>
    /// 正方体线框；起点与终点为正面的对角点，深度向右上，Shift 约束为正方形
    /// </summary>
    Cube
}

/// <summary>
/// 盖章动作（克隆选区或粘贴剪贴板墨迹）
/// </summary>
public enum StampAction
{
    /// <summary>
    /// 无盖章动作
    /// </summary>
    None,
    /// <summary>
    /// 克隆选区墨迹
    /// </summary>
    Clone,
    /// <summary>
    /// 粘贴剪贴板中的墨迹
    /// </summary>
    Paste
}

/// <summary>
/// 空白处拖动创建选区的方式
/// </summary>
public enum SelectionDragMode
{
    /// <summary>
    /// 套索圈选
    /// </summary>
    Lasso,
    /// <summary>
    /// 对角线矩形框选
    /// </summary>
    Rectangle
}

/// <summary>
/// 鼠标滚轮动作模式
/// </summary>
public enum MouseWheelAction
{
    /// <summary>
    /// 滚动画布
    /// </summary>
    Scroll,
    /// <summary>
    /// 缩放画布
    /// </summary>
    Zoom,
    /// <summary>
    /// 忽略鼠标滚轮
    /// </summary>
    None
}
