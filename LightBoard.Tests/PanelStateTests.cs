using System.IO;
using System.Text.Json;

namespace LightBoard.Tests;

// 对应：LightBoard/Panel/PanelState.cs
public class PanelStateTests
{
    [Fact]
    public void Normalized_UndefinedSide_DefaultsToRight( )
    {
        var state = new PanelState { Side = (PanelSide) 7, Offset = 0.25 }.Normalized( );

        Assert.Equal(PanelSide.Right, state.Side);
        Assert.Equal(0.25, state.Offset);
    }

    [Fact]
    public void Normalized_OffsetOutsideRange_Clamps( )
    {
        Assert.Equal(0, new PanelState { Offset = -1 }.Normalized( ).Offset);
        Assert.Equal(1, new PanelState { Offset = 2 }.Normalized( ).Offset);
    }

    [Fact]
    public void Normalized_OffsetNotFinite_DefaultsToHalf( )
    {
        Assert.Equal(0.5, new PanelState { Offset = double.NaN }.Normalized( ).Offset);
        Assert.Equal(0.5, new PanelState { Offset = double.PositiveInfinity }.Normalized( ).Offset);
    }

    [Fact]
    public void RoundTrip_KeepsSideAndOffset( )
    {
        var state = new PanelState { Side = PanelSide.Left, Offset = 0.25 };

        var json = JsonSerializer.Serialize(state, PanelStateContext.Default.PanelState);
        var roundTrip = JsonSerializer.Deserialize(json, PanelStateContext.Default.PanelState);

        Assert.Contains("\"Side\": \"Left\"", json);
        Assert.Equal(state, roundTrip);
    }

    [Fact]
    public void Load_MissingFile_ReturnsDefault( )
    {
        var path = TempPath( );
        var state = PanelStateStore.Load(path);

        Assert.Equal(PanelSide.Right, state.Side);
        Assert.Equal(0.5, state.Offset);
    }

    [Fact]
    public void Load_CorruptFile_ReturnsDefault( )
    {
        var path = TempPath( );
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{");
        try
        {
            var state = PanelStateStore.Load(path);

            Assert.Equal(PanelSide.Right, state.Side);
            Assert.Equal(0.5, state.Offset);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Fact]
    public void SaveThenLoad_KeepsNormalizedState( )
    {
        var path = TempPath( );
        try
        {
            PanelStateStore.Save(path, new PanelState { Side = PanelSide.Left, Offset = 0.75 });

            var state = PanelStateStore.Load(path);

            Assert.Equal(PanelSide.Left, state.Side);
            Assert.Equal(0.75, state.Offset);
        }
        finally
        {
            if (Directory.Exists(Path.GetDirectoryName(path)!))
            {
                Directory.Delete(Path.GetDirectoryName(path)!, true);
            }
        }
    }

    private static string TempPath( )
    {
        return Path.Join(Path.GetTempPath( ), "LightBoardTests", Guid.NewGuid( ).ToString("N"), "panel.json");
    }
}
