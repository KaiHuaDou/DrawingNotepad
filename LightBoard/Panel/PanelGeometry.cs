using System;

namespace LightBoard;

/// <summary>
/// 面板窗口在屏幕上的矩形，单位为调用方给定的同一长度单位
/// </summary>
internal readonly record struct PanelBounds(double Left, double Top, double Width, double Height);

/// <summary>
/// 侧边面板的停靠几何：纯计算，不读取窗口与显示器状态
/// </summary>
internal static class PanelGeometry
{
    /// <summary>
    /// 窗口中心到哪条边更近；等距时取左边
    /// </summary>
    public static PanelSide NearestSide(double centerX, double workLeft, double workRight)
    {
        return centerX - workLeft <= workRight - centerX ? PanelSide.Left : PanelSide.Right;
    }

    /// <summary>
    /// 窗口中心在显示器工作区高度中的比例，夹到 0~1
    /// </summary>
    public static double OffsetFromCenter(double centerY, double workTop, double workHeight)
    {
        return workHeight <= 0 ? 0.5 : Math.Clamp((centerY - workTop) / workHeight, 0, 1);
    }

    /// <summary>
    /// 按停靠边与中心比例算窗口矩形：贴边放置，竖直方向夹在工作区内
    /// </summary>
    public static PanelBounds Place(
        PanelSide side,
        double offset,
        double width,
        double height,
        double workLeft,
        double workTop,
        double workWidth,
        double workHeight)
    {
        var left = side == PanelSide.Left ? workLeft : workLeft + workWidth - width;
        var maxTop = Math.Max(workTop, workTop + workHeight - height);
        var centerY = workTop + workHeight * Math.Clamp(offset, 0, 1);
        var top = Math.Clamp(centerY - height / 2, workTop, maxTop);
        return new(left, top, width, height);
    }
}
