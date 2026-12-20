using System.Windows.Ink;

namespace InkCanvasNext;

internal static class DrawingAttributesExtension
{
    internal static DrawingAttributes CloneWithoutFit(this DrawingAttributes value)
    {
        var copy = value.Clone( );
        copy.FitToCurve = false;
        return copy;
    }
}
