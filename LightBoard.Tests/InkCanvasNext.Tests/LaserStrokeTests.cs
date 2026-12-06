using System.Windows;
using System.Windows.Ink;
using System.Windows.Media;

namespace InkCanvasNext.Tests;

/// <summary>激光笔轨迹的分段、去重与过期</summary>
public class LaserStrokeTests
{
    [Fact]
    public void Add_TwoChunks_KeepsAllPoints( )
    {
        StaTest.Run(( ) =>
        {
            var layer = new VisualCanvas( );
            var stroke = new LaserStroke(layer, Attributes( ));

            for (var i = 0; i < 20; i++)
            {
                stroke.Add(new Point(i, 0), i);
            }

            Assert.Equal(2, stroke.VisualCount);
            Assert.Equal(21, stroke.PointCount);
        });
    }

    [Fact]
    public void Expire_TrimsHeadChunk( )
    {
        StaTest.Run(( ) =>
        {
            var layer = new VisualCanvas( );
            var stroke = new LaserStroke(layer, Attributes( ));

            for (var i = 0; i < 10; i++)
            {
                stroke.Add(new Point(i, 0), i);
            }

            stroke.Expire(5);

            Assert.Equal(5, stroke.PointCount);
            Assert.Equal(1, stroke.VisualCount);
        });
    }

    [Fact]
    public void Expire_AllExpired_RemovesVisual( )
    {
        StaTest.Run(( ) =>
        {
            var layer = new VisualCanvas( );
            var stroke = new LaserStroke(layer, Attributes( ));

            stroke.Add(new Point(0, 0), 0);
            stroke.Add(new Point(1, 0), 1);
            stroke.Add(new Point(2, 0), 2);

            stroke.Expire(3);

            Assert.True(stroke.IsEmpty);
            Assert.Equal(0, stroke.VisualCount);
            Assert.Equal(0, layer.VisualCount);
        });
    }

    [Fact]
    public void Add_DuplicatePoint_Ignored( )
    {
        StaTest.Run(( ) =>
        {
            var layer = new VisualCanvas( );
            var stroke = new LaserStroke(layer, Attributes( ));

            stroke.Add(new Point(10, 10), 0);
            stroke.Add(new Point(10, 10), 1);

            Assert.Equal(1, stroke.PointCount);
        });
    }

    [Fact]
    public void Add_AfterFullExpiry_StartsVisibleChunk( )
    {
        StaTest.Run(( ) =>
        {
            var layer = new VisualCanvas( );
            var stroke = new LaserStroke(layer, Attributes( ));

            stroke.Add(new Point(0, 0), 0);
            stroke.Add(new Point(1, 0), 1);

            stroke.Expire(10);
            Assert.True(stroke.IsEmpty);
            Assert.Equal(0, layer.VisualCount);

            stroke.Add(new Point(2, 0), 11);

            Assert.Equal(1, stroke.VisualCount);
            Assert.Equal(1, layer.VisualCount);
            Assert.NotNull(stroke.HeadGeometry);
        });
    }

    [Fact]
    public void SinglePoint_DrawsDot( )
    {
        StaTest.Run(( ) =>
        {
            var layer = new VisualCanvas( );
            var stroke = new LaserStroke(layer, Attributes( ));

            stroke.Add(new Point(10, 10), 0);

            Assert.Equal(1, stroke.VisualCount);
            Assert.NotNull(stroke.HeadGeometry);
        });
    }

    private static DrawingAttributes Attributes( )
    {
        return new DrawingAttributes
        {
            Color = Colors.White,
            Width = 3,
            Height = 3,
            StylusTip = StylusTip.Ellipse
        };
    }
}
