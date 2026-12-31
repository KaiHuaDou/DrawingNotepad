using System.Windows;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;

// 对应：LightBoard/InkCanvasNext/Rendering/StrokeVisual.cs
namespace InkCanvasNext.Tests;

/// <summary>
/// 自绘笔画：点数完整、设备触点描述、长笔画与荧光笔提交后不丢点
/// </summary>
public class StrokeVisualTests
{
    private static readonly Point Start = new(100, 100);

    // 笔设备上报的触点描述带 PacketStatus 等设备属性
    private static readonly StylusPointDescription DeviceDescription = new(
    [
        new StylusPointPropertyInfo(StylusPointProperties.X),
        new StylusPointPropertyInfo(StylusPointProperties.Y),
        new StylusPointPropertyInfo(StylusPointProperties.NormalPressure),
        new StylusPointPropertyInfo(StylusPointProperties.PacketStatus)
    ]);

    private static StrokeVisual Create(DrawingAttributes attributes, TaperParameters? taper = null)
    {
        return new StrokeVisual(attributes, new StylusPoint(Start.X, Start.Y), taper);
    }

    private static DrawingAttributes Pen( )
    {
        return new DrawingAttributes
        {
            Width = 6,
            Height = 6,
            Color = Colors.White
        };
    }

    [Fact]
    public void AddRedrawCleanup_TracksPoints( )
    {
        StaTest.Run(( ) =>
        {
            var visual = Create(Pen( ), new TaperParameters { Points = 8 });
            visual.VisualCanvas = new VisualCanvas( );

            visual.Redraw( );
            Assert.Single(visual.Stroke.StylusPoints);

            visual.Add(new StylusPoint(200, 100));
            visual.Add(new StylusPoint(300, 100));
            visual.Redraw( );
            Assert.Equal(3, visual.Stroke.StylusPoints.Count);

            visual.Cleanup( );
        });
    }

    [Fact]
    public void LongStroke_KeepsAllPoints( )
    {
        StaTest.Run(( ) =>
        {
            var visual = Create(Pen( ), new TaperParameters { Points = 8 });
            for (var i = 1; i < 200; i++)
            {
                visual.Add(new StylusPoint(Start.X + i, Start.Y));
            }

            var stroke = visual.BuildStroke( );

            Assert.NotNull(stroke);
            Assert.Equal(200, stroke.StylusPoints.Count);
            visual.Cleanup( );
        });
    }

    [Fact]
    public void BuildStroke_WetOff_StillAppliesDryTaper( )
    {
        StaTest.Run(( ) =>
        {
            var visual = Create(Pen( ), new TaperParameters { Points = 8, Wet = false });
            for (var i = 1; i < 40; i++)
            {
                visual.Add(new StylusPoint(Start.X + i * 5, Start.Y));
            }

            var stroke = visual.BuildStroke( );

            Assert.NotNull(stroke);
            Assert.Equal(0, (double) stroke.StylusPoints[^1].PressureFactor, 5);
            visual.Cleanup( );
        });
    }

    [Fact]
    public void HighlighterStroke_KeepsAllPointsAndAttributes( )
    {
        StaTest.Run(( ) =>
        {
            var attributes = Pen( );
            attributes.IsHighlighter = true;
            attributes.Color = Colors.Yellow;

            var visual = Create(attributes, new TaperParameters { Points = 8 });
            for (var i = 1; i < 200; i++)
            {
                visual.Add(new StylusPoint(Start.X + i, Start.Y));
            }

            var stroke = visual.BuildStroke( );

            Assert.NotNull(stroke);
            Assert.Equal(200, stroke.StylusPoints.Count);
            Assert.True(stroke.DrawingAttributes.IsHighlighter);
            visual.Cleanup( );
        });
    }

    [Fact]
    public void Add_DuplicatePosition_Ignored( )
    {
        StaTest.Run(( ) =>
        {
            var visual = Create(Pen( ), new TaperParameters { Points = 8 });
            visual.Add(new StylusPoint(Start.X + 10, Start.Y));
            visual.Add(new StylusPoint(Start.X + 10, Start.Y));
            visual.Add(new StylusPoint(Start.X + 20, Start.Y));

            Assert.Equal(3, visual.Stroke.StylusPoints.Count);
            visual.Cleanup( );
        });
    }

    [Fact]
    public void Begin_AcceptsDevicePointDescription( )
    {
        StaTest.Run(( ) =>
        {
            var initial = new StylusPoint(Start.X, Start.Y, 0.5f, DeviceDescription, [0]);
            var visual = new StrokeVisual(Pen( ), initial, null)
            {
                VisualCanvas = new VisualCanvas( )
            };
            visual.Add(new StylusPoint(200, 100, 0.5f, DeviceDescription, [0]));

            Assert.Equal(2, visual.Stroke.StylusPoints.Count);
            Assert.Same(DeviceDescription, visual.Stroke.StylusPoints.Description);

            visual.Cleanup( );
        });
    }

    [Fact]
    public void Redraw_AppendsBodyVisuals_Incrementally( )
    {
        StaTest.Run(( ) =>
        {
            var visual = Create(Pen( ), null);
            var layer = new VisualCanvas( );
            visual.VisualCanvas = layer;

            visual.Redraw( );
            var root = (ContainerVisual) VisualTreeHelper.GetChild(layer, 0);
            Assert.Equal(1, VisualTreeHelper.GetChildrenCount(root));

            visual.Add(new StylusPoint(200, 100));
            visual.Redraw( );
            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(root));

            visual.Add(new StylusPoint(300, 100));
            visual.Redraw( );
            Assert.Equal(3, VisualTreeHelper.GetChildrenCount(root));
            Assert.Equal(1, layer.VisualCount);

            visual.Cleanup( );
            Assert.Equal(0, layer.VisualCount);
        });
    }

    [Fact]
    public void Redraw_ReusesTailVisual_WhileBodyVisualsAccumulate( )
    {
        StaTest.Run(( ) =>
        {
            var visual = Create(Pen( ), new TaperParameters { Points = 3 });
            var layer = new VisualCanvas( );
            visual.VisualCanvas = layer;

            visual.Redraw( );
            var root = (ContainerVisual) VisualTreeHelper.GetChild(layer, 0);
            Assert.Equal(1, VisualTreeHelper.GetChildrenCount(root));

            visual.Add(new StylusPoint(200, 100));
            visual.Redraw( );
            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(root));

            visual.Add(new StylusPoint(300, 100));
            visual.Redraw( );
            visual.Add(new StylusPoint(400, 100));
            visual.Redraw( );
            Assert.Equal(2, VisualTreeHelper.GetChildrenCount(root));

            visual.Add(new StylusPoint(500, 100));
            visual.Redraw( );
            Assert.Equal(3, VisualTreeHelper.GetChildrenCount(root));

            visual.Cleanup( );
        });
    }
}
