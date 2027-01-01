namespace LightBoard.Tests;

// 对应：LightBoard/Panel/PanelGeometry.cs
public class PanelGeometryTests
{
    [Fact]
    public void NearestSide_LeftHalf_ReturnsLeft( )
    {
        Assert.Equal(PanelSide.Left, PanelGeometry.NearestSide(400, 0, 1920));
    }

    [Fact]
    public void NearestSide_RightHalf_ReturnsRight( )
    {
        Assert.Equal(PanelSide.Right, PanelGeometry.NearestSide(1500, 0, 1920));
    }

    [Fact]
    public void NearestSide_Middle_ReturnsLeft( )
    {
        Assert.Equal(PanelSide.Left, PanelGeometry.NearestSide(960, 0, 1920));
    }

    [Fact]
    public void OffsetFromCenter_Middle_ReturnsHalf( )
    {
        Assert.Equal(0.5, PanelGeometry.OffsetFromCenter(540, 0, 1080));
    }

    [Fact]
    public void OffsetFromCenter_Outside_ClampsToEnds( )
    {
        Assert.Equal(0, PanelGeometry.OffsetFromCenter(-100, 0, 1080));
        Assert.Equal(1, PanelGeometry.OffsetFromCenter(2000, 0, 1080));
    }

    [Fact]
    public void OffsetFromCenter_ZeroHeight_ReturnsHalf( )
    {
        Assert.Equal(0.5, PanelGeometry.OffsetFromCenter(100, 0, 0));
    }

    [Fact]
    public void Place_LeftSide_FlushLeftAndCentered( )
    {
        var bounds = PanelGeometry.Place(PanelSide.Left, 0.5, 60, 300, 0, 0, 1920, 1080);

        Assert.Equal(new PanelBounds(0, 390, 60, 300), bounds);
    }

    [Fact]
    public void Place_RightSide_FlushRightAndCentered( )
    {
        var bounds = PanelGeometry.Place(PanelSide.Right, 0.5, 60, 300, 0, 0, 1920, 1080);

        Assert.Equal(new PanelBounds(1860, 390, 60, 300), bounds);
    }

    [Fact]
    public void Place_NearTop_SticksToTop( )
    {
        var bounds = PanelGeometry.Place(PanelSide.Right, 0, 60, 300, 0, 0, 1920, 1080);

        Assert.Equal(0, bounds.Top);
    }

    [Fact]
    public void Place_NearBottom_SticksToBottom( )
    {
        var bounds = PanelGeometry.Place(PanelSide.Right, 1, 60, 300, 0, 0, 1920, 1080);

        Assert.Equal(780, bounds.Top);
    }

    [Fact]
    public void Place_HeightChanges_KeepsCenter( )
    {
        var collapsed = PanelGeometry.Place(PanelSide.Right, 0.5, 32, 96, 100, 50, 1920, 1080);
        var expanded = PanelGeometry.Place(PanelSide.Right, 0.5, 56, 320, 100, 50, 1920, 1080);

        Assert.Equal(collapsed.Top + collapsed.Height / 2, expanded.Top + expanded.Height / 2);
        Assert.Equal(2020 - 56, expanded.Left);
    }

    [Fact]
    public void Place_TallerThanWorkArea_SticksToTop( )
    {
        var bounds = PanelGeometry.Place(PanelSide.Left, 0.5, 60, 1200, 0, 0, 1920, 1080);

        Assert.Equal(0, bounds.Top);
        Assert.Equal(1200, bounds.Height);
    }
}
