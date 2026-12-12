using System.Windows.Controls;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

internal static class ToolEntry
{
    public static void Enter(MainWindowHost host, InkCanvasNextMode mode)
    {
        switch (mode)
        {
            case InkCanvasNextMode.Ink:
                break;
            case InkCanvasNextMode.EraseStroke:
                ToolDriver.ClickRadio(host, host.Window.EraseStrokeRadio);
                break;
            case InkCanvasNextMode.EraseArea:
                ToolDriver.ClickRadio(host, host.Window.EraseAreaRadio);
                break;
            case InkCanvasNextMode.Select:
                ToolDriver.ClickRadio(host, host.Window.SelectRadio);
                break;
            case InkCanvasNextMode.Shape:
                throw new ArgumentException("形状入口使用 ShapeKind 重载", nameof(mode));
            case InkCanvasNextMode.Laser:
                ToolDriver.Toggle(host.Window.LaserPenToggle, true);
                break;
        }
    }

    public static void Enter(MainWindowHost host, ShapeKind shape)
    {
        ToolDriver.ClickRadio(host, ShapeRadio(host, shape));
    }

    public static RadioButton ShapeRadio(MainWindowHost host, ShapeKind shape)
    {
        return shape switch
        {
            ShapeKind.Line => host.Window.LineRadio,
            ShapeKind.Arrow => host.Window.ArrowLineRadio,
            ShapeKind.Rectangle => host.Window.RectangleRadio,
            ShapeKind.Circle => host.Window.CircleRadio,
            _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null)
        };
    }
}
