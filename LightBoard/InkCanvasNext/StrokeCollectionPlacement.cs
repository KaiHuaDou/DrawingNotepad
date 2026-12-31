using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext;

internal static class StrokeCollectionPlacement
{
    internal static void MoveTopLeftTo(this StrokeCollection strokes, Point point)
    {
        var bounds = strokes.GetBounds( );
        if (bounds.IsEmpty)
        {
            return;
        }

        var matrix = new Matrix(1, 0, 0, 1, point.X - bounds.Left, point.Y - bounds.Top);
        foreach (var stroke in strokes)
        {
            stroke.Transform(matrix, false);
        }
    }

    internal static void CenterAt(this StrokeCollection strokes, Point point)
    {
        var bounds = strokes.GetBounds( );
        if (bounds.IsEmpty)
        {
            return;
        }

        var offsetX = point.X - (bounds.Left + bounds.Width / 2);
        var offsetY = point.Y - (bounds.Top + bounds.Height / 2);
        var matrix = new Matrix(1, 0, 0, 1, offsetX, offsetY);
        foreach (var stroke in strokes)
        {
            stroke.Transform(matrix, false);
        }
    }
}
