using System.Windows;
using System.Windows.Ink;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

internal static class TestSelection
{
    /// <summary>
    /// 经真实套索手势选中给定笔画；调用方需先让画布进入选择工具
    /// </summary>
    internal static void ForceSelection(InkCanvasNext.InkCanvasNext canvas, StrokeCollection strokes)
    {
        EnsureWindowShown(canvas);

        // 选择入口只在选择工具下生效；调用方未提前进入时补上
        if (canvas.DrawingAttributes.Mode != InkCanvasNextMode.Select)
        {
            canvas.DrawingAttributes = canvas.DrawingAttributes with { Mode = InkCanvasNextMode.Select };
        }

        var bounds = strokes.GetBounds( );
        if (bounds.IsEmpty)
        {
            return;
        }

        // 点选是真实选区入口：落在笔画中心即可命中；多笔场景用包围盒套索
        var pointer = canvas.MousePointer;
        if (strokes.Count == 1)
        {
            var center = new Point(bounds.Left + bounds.Width / 2, bounds.Top + bounds.Height / 2);
            pointer.Down(ToCanvas(canvas, center));
            pointer.Up(ToCanvas(canvas, center));
            return;
        }

        bounds.Inflate(10, 10);
        var topLeft = ToCanvas(canvas, bounds.TopLeft);

        pointer.Down(topLeft);
        pointer.Move(ToCanvas(canvas, bounds.TopRight));
        pointer.Move(ToCanvas(canvas, bounds.BottomRight));
        pointer.Move(ToCanvas(canvas, bounds.BottomLeft));
        pointer.Move(topLeft);
        pointer.Up(topLeft);
    }

    // 合成触点需要 PresentationSource 才能送达画布；HwndSource 宿主已经具备，窗口宿主需要先显示
    internal static void EnsureWindowShown(InkCanvasNext.InkCanvasNext canvas)
    {
        if (PresentationSource.FromVisual(canvas) is not null)
        {
            return;
        }

        var window = Window.GetWindow(canvas);
        if (window?.IsVisible != false)
        {
            return;
        }

        window.WindowState = WindowState.Normal;
        window.ShowActivated = false;
        window.Show( );
        window.UpdateLayout( );
    }

    private static Point ToCanvas(InkCanvasNext.InkCanvasNext canvas, Point content)
    {
        return canvas.InnerCanvas.TranslatePoint(content, canvas);
    }
}
