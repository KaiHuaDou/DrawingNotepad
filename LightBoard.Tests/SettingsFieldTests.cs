using InkCanvasNext;

namespace LightBoard.Tests;

// 对应：LightBoard/Settings/SettingsField.cs
public class SettingsFieldTests
{
    [Fact]
    public void Field_OutOfRange_HasErrors( )
    {
        var field = Number(1, 200);

        field.Text = "0";
        Assert.True(field.HasErrors);

        field.Text = "201";
        Assert.True(field.HasErrors);

        field.Text = "";
        Assert.True(field.HasErrors);

        field.Text = "200";
        Assert.False(field.HasErrors);
    }

    [Fact]
    public void Field_NonNumeric_HasErrors( )
    {
        var field = Number(1, 200);

        foreach (var text in new[] { "abc", "--1", "1e", "0.5" })
        {
            field.Text = text;
            Assert.True(field.HasErrors, text);
        }
    }

    [Fact]
    public void Field_Integer_RejectsFraction( )
    {
        var field = Number(10, 1000, 10, isInteger: true);

        field.Text = "200.5";
        Assert.True(field.HasErrors);

        field.Text = "200";
        Assert.False(field.HasErrors);
    }

    [Fact]
    public void Field_Step_ClampsToRange( )
    {
        var field = Number(0, 1000, 8);

        field.Text = "96";
        field.Step(1);
        Assert.Equal("104", field.Text);

        field.Text = "1000";
        field.Step(1);
        Assert.Equal("1000", field.Text);

        field.Text = "0";
        field.Step(-1);
        Assert.Equal("0", field.Text);
    }

    [Fact]
    public void Field_Step_FromInvalidText_StartsAtDefault( )
    {
        var field = Number(0, 100);

        field.Text = "abc";
        field.Step(-1);

        Assert.Equal("7", field.Text);
        Assert.False(field.HasErrors);
    }

    [Fact]
    public void Field_Apply_WritesValue( )
    {
        var field = Number(0, 100);

        field.Text = "42";

        Assert.Equal(42, field.Apply(new LightBoardSettings( )).EraserPalmExtra);
    }

    [Fact]
    public void Field_Clear_ReturnsToUnset( )
    {
        var field = Number(0, 100);

        field.Text = "42";
        Assert.True(field.IsSet);

        field.Clear( );

        Assert.False(field.IsSet);
        Assert.Null(field.Apply(new LightBoardSettings( )).EraserPalmExtra);
        Assert.Equal(EraserParameters.PalmExtraDefault.ToString("0.####"), field.Text);
    }

    private static SettingsField Number(double min, double max, double step = 1, bool isInteger = false)
    {
        return new SettingsField("项", nameof(LightBoardSettings.EraserPalmExtra), "DIP", min, max, step, isInteger,
            settings => settings.EffectiveEraserPalmExtra,
            settings => settings.EraserPalmExtra,
            (settings, value) => settings with { EraserPalmExtra = value });
    }
}
