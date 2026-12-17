using System;
using System.IO;
using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace InkCanvasNext;

/// <summary>
/// 墨迹渲染：导出位图与页面缩略图
/// </summary>
public static class StrokeCollectionExtension
{
    // TODO: 缩略图尺寸与默认底色仍写死，后续按页面与设置开放
    internal const int PreviewWidth = 300;
    internal const int PreviewHeight = PreviewWidth / 16 * 9;

    internal const double FallbackCanvasWidth = 1920;
    internal const double FallbackCanvasHeight = 1080;

    internal const double RenderPadding = 64;

    private static readonly SolidColorBrush Background = CreateBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));

    /// <summary>
    /// 未指定画布底色时导出使用的颜色
    /// </summary>
    public static Color DefaultCanvasColor => Background.Color;

    /// <summary>
    /// 按缩放比例导出位图；canvas 为画布底色，background 须已冻结
    /// </summary>
    public static RenderTargetBitmap Render(
        this StrokeCollection strokes,
        DpiScale dpi,
        int scale = 100,
        Color? canvas = null,
        ImageSource? background = null,
        Rect? box = null)
    {
        var ratio = scale / 100.0;
        var bounds = strokes.ContentBounds(background, box);

        var matrix = new Matrix(ratio, 0, 0, ratio,
            -bounds.X * ratio,
            -bounds.Y * ratio);
        var visual = strokes.CreateVisual(
            new Rect(0, 0, bounds.Width * ratio, bounds.Height * ratio),
            matrix,
            CanvasBrush(canvas),
            background,
            box);

        var pixelWidth = Math.Max(1, (int) Math.Ceiling(bounds.Width * ratio * dpi.DpiScaleX));
        var pixelHeight = Math.Max(1, (int) Math.Ceiling(bounds.Height * ratio * dpi.DpiScaleY));

        var image = new RenderTargetBitmap(
            pixelWidth, pixelHeight,
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32
        );
        image.Render(visual);
        image.Freeze( );

        return image;
    }

    /// <summary>
    /// 按缩放比例导出 PNG 文件；canvas 为画布底色
    /// </summary>
    public static void ExportPng(
        this StrokeCollection strokes,
        string fileName,
        DpiScale dpi,
        int scale = 100,
        Color? canvas = null,
        ImageSource? background = null,
        Rect? box = null)
    {
        var image = strokes.Render(dpi, scale, canvas, background, box);
        var encoder = new PngBitmapEncoder( );
        encoder.Frames.Add(BitmapFrame.Create(image));

        using var stream = new FileStream(fileName, FileMode.Create);
        encoder.Save(stream);
    }

    /// <summary>
    /// 生成空缩略图；canvas 为底色，Fit 为 null
    /// </summary>
    public static PreviewResult PreviewEmpty(Color? canvas = null)
    {
        var visual = new DrawingVisual( );
        using (var context = visual.RenderOpen( ))
        {
            context.DrawRectangle(CanvasBrush(canvas), null, new Rect(0, 0, PreviewWidth, PreviewHeight));
        }

        var bitmap = new RenderTargetBitmap(PreviewWidth, PreviewHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze( );
        return new PreviewResult(bitmap, null);
    }

    /// <summary>
    /// 生成页面缩略图；canvas 为底色。可在后台线程调用，background 须已冻结
    /// 内容边界退化时位图仍有底色，Fit 为 null
    /// </summary>
    public static PreviewResult Preview(
        this StrokeCollection strokes,
        ImageSource? background = null,
        Rect? box = null,
        Color? canvas = null)
    {
        var bounds = strokes.NaturalBounds(background, box);

        var matrix = Matrix.Identity;
        PreviewFit? fit = null;

        if (!bounds.IsEmpty)
        {
            var scaleX = PreviewWidth / bounds.Width;
            var scaleY = PreviewHeight / bounds.Height;
            var scale = Math.Min(scaleX, scaleY);

            if (double.IsFinite(scale) && scale > 0)
            {
                var centerX = bounds.Left + bounds.Width / 2;
                var centerY = bounds.Top + bounds.Height / 2;
                var offsetX = PreviewWidth / 2 - centerX * scale;
                var offsetY = PreviewHeight / 2 - centerY * scale;
                matrix = new Matrix(scale, 0, 0, scale, offsetX, offsetY);
                fit = new PreviewFit(scale, offsetX, offsetY);
            }
        }

        var visual = strokes.CreateVisual(
            new Rect(0, 0, PreviewWidth, PreviewHeight), matrix, CanvasBrush(canvas), background, box);

        var render = new RenderTargetBitmap(PreviewWidth, PreviewHeight, 96, 96, PixelFormats.Pbgra32);
        render.Render(visual);
        render.Freeze( );
        return new PreviewResult(render, fit);
    }

    private static SolidColorBrush CreateBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze( );
        return brush;
    }

    private static SolidColorBrush CanvasBrush(Color? color)
    {
        return color is { } value ? CreateBrush(value) : Background;
    }

    private static DrawingVisual CreateVisual(
        this StrokeCollection strokes,
        Rect bounds,
        Matrix transform,
        Brush background,
        ImageSource? image = null,
        Rect? box = null)
    {
        var visual = new DrawingVisual( );
        using (var context = visual.RenderOpen( ))
        {
            context.DrawRectangle(background, null, bounds);
            if (image is not null && box is { } fitBox)
            {
                // 背景按世界坐标矩形绘制，与墨迹共用同一变换，保证叠加位置一致。
                context.PushTransform(new MatrixTransform(transform));
                try
                {
                    context.DrawImage(image, ImageBounds(fitBox, image));
                }
                finally
                {
                    context.Pop( );
                }
            }

            foreach (var stroke in strokes)
            {
                var copy = stroke.Clone( );
                copy.Transform(transform, true);
                copy.Draw(context);
            }
        }

        return visual;
    }

    /// <summary>
    /// 背景图在内容坐标中的显示矩形，等比装进盒子并在盒内居中
    /// </summary>
    // 与 SetDocumentPage 的布局适配使用同一公式
    public static Rect ImageBounds(Rect box, ImageSource image)
    {
        var width = image.Width;
        var height = image.Height;
        if (!(width > 0) || !(height > 0))
        {
            return box;
        }

        var k = Math.Min(box.Width / width, box.Height / height);
        width *= k;
        height *= k;

        return new Rect(box.X + (box.Width - width) / 2, box.Y + (box.Height - height) / 2, width, height);
    }

    /// <summary>
    /// 墨迹与背景图合并后的边界；两者皆空时返回空矩形
    /// </summary>
    internal static Rect NaturalBounds(this StrokeCollection strokes, ImageSource? background, Rect? box)
    {
        var bounds = strokes.GetBounds( );
        if (background is not null && box is { } fitBox)
        {
            bounds.Union(ImageBounds(fitBox, background));
        }

        return bounds;
    }

    /// <summary>
    /// 导出裁剪框，空页使用固定画布尺寸，四周留白
    /// </summary>
    public static Rect ContentBounds(this StrokeCollection strokes, ImageSource? background = null, Rect? box = null)
    {
        var bounds = strokes.NaturalBounds(background, box);
        if (bounds.IsEmpty)
        {
            bounds = new Rect(0, 0, FallbackCanvasWidth, FallbackCanvasHeight);
        }

        bounds.Inflate(RenderPadding, RenderPadding);
        return bounds;
    }
}
