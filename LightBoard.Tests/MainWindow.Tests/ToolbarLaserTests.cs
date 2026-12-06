using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;

using InkCanvasNext;

namespace LightBoard.Tests.Toolbar;

[Collection("Toolbar")]
public class ToolbarLaserTests
{
    [Fact]
    public void Ink_ClickLaser_AppliesLaserProfile( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            var pen = host.Canvas.DrawingAttributes.DrawingAttributes.Clone( );

            ToolDriver.Toggle(host.Window.LaserPenToggle, true);

            var tool = host.Canvas.DrawingAttributes;
            Assert.Equal(InkCanvasNextMode.Laser, tool.Mode);
            Assert.Equal(StampAction.None, tool.Stamp);
            Assert.False(tool.DrawingAttributes.IsHighlighter);
            Assert.Equal(ToolSession.LaserColor, tool.DrawingAttributes.Color);
            Assert.Equal(pen.Width, tool.DrawingAttributes.Width);
            Assert.True(host.Window.LaserPenToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Laser_ClickLaserAgain_ReturnsInk( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );

            ToolDriver.Toggle(host.Window.LaserPenToggle, true);
            ToolDriver.Toggle(host.Window.LaserPenToggle, false);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.False(host.Window.LaserPenToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Laser_PickColor_LeavesLaserAndChangesPen( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.LaserPenToggle, true);
            var color = host.OtherColor;
            var expected = MainWindowHost.ColorOf(color);

            ToolDriver.ClickRadio(host, color);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(expected, host.Canvas.DrawingAttributes.DrawingAttributes.Color);
            Assert.False(host.Window.LaserPenToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Laser_PickThickness_LeavesLaserAndChangesPen( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.LaserPenToggle, true);
            var thickness = host.CoarsestThickness;

            ToolDriver.ClickRadio(host, thickness);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.Equal(ToolValue.GetThickness(thickness), host.Canvas.DrawingAttributes.DrawingAttributes.Width);
            Assert.False(host.Window.LaserPenToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Laser_EnterHighlighter_LeavesLaser( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.LaserPenToggle, true);

            ToolDriver.Toggle(host.Window.HighlighterToggle, true);

            Assert.Equal(InkCanvasNextMode.Ink, host.Canvas.DrawingAttributes.Mode);
            Assert.True(host.Canvas.DrawingAttributes.DrawingAttributes.IsHighlighter);
            Assert.False(host.Window.LaserPenToggle.IsChecked);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void Select_EnterLaser_LeavesSelection( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            host.Canvas.Strokes.Add(new Stroke(
                new StylusPointCollection { new StylusPoint(100, 100), new StylusPoint(200, 100) },
                new DrawingAttributes( )));
            InkCanvasNextCommands.SelectAll.Execute(null, host.Canvas);
            Assert.True(host.Canvas.HasSelection);

            ToolDriver.Toggle(host.Window.LaserPenToggle, true);

            Assert.Equal(InkCanvasNextMode.Laser, host.Canvas.DrawingAttributes.Mode);
            Assert.False(host.Canvas.HasSelection);
            ToolbarAssertions.AssertConsistent(host);
        });
    }

    [Fact]
    public void ClearScreen_ClearsLaserTrail( )
    {
        UiThread.Run(( ) =>
        {
            using var host = new MainWindowHost( );
            ToolDriver.Toggle(host.Window.LaserPenToggle, true);
            host.Canvas.Laser.Start(host.Canvas.DrawingAttributes.DrawingAttributes, new Point(100, 100));
            Assert.True(host.Canvas.Laser.VisualCount > 0);

            ToolDriver.Click(host.Window.EraseAllButton);

            Assert.Equal(0, host.Canvas.Laser.VisualCount);
        });
    }
}
