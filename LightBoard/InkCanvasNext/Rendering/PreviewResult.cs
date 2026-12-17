using System.Windows;
using System.Windows.Media.Imaging;

namespace InkCanvasNext;

/// <summary>
/// 内容坐标到缩略图坐标的相似变换
/// </summary>
public readonly record struct PreviewFit(double Scale, double OffsetX, double OffsetY)
{
    /// <summary>
    /// 内容点映射到缩略图
    /// </summary>
    public Point ToPreview(Point content)
    {
        return new Point(content.X * Scale + OffsetX, content.Y * Scale + OffsetY);
    }

    /// <summary>
    /// 内容矩形映射到缩略图
    /// </summary>
    public Rect ToPreview(Rect content)
    {
        return new Rect(
            content.X * Scale + OffsetX,
            content.Y * Scale + OffsetY,
            content.Width * Scale,
            content.Height * Scale);
    }

    /// <summary>
    /// 内容坐标整体平移后，同一内容点仍落在原位的新变换
    /// </summary>
    public PreviewFit Rebase(Vector contentShift)
    {
        return this with
        {
            OffsetX = OffsetX - contentShift.X * Scale,
            OffsetY = OffsetY - contentShift.Y * Scale
        };
    }
}

/// <summary>
/// 缩略图位图与其内容变换；内容边界为空时 Fit 为 null
/// </summary>
public readonly record struct PreviewResult(RenderTargetBitmap Bitmap, PreviewFit? Fit);
