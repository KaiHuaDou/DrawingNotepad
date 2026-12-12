// 对应：LightBoard/Tools/ColorPalette.cs。
using System.Windows.Media;

namespace LightBoard.Tests.Toolbar;

public class ColorPaletteTests
{
    [Theory]
    [InlineData(0x1E, 0x1E, 0x1E, false)]
    [InlineData(0xE6, 0xE6, 0xE6, true)]
    [InlineData(0xFF, 0x43, 0x45, false)]
    [InlineData(0xF9, 0x97, 0x39, false)]
    [InlineData(0xEC, 0xD2, 0x01, true)]
    [InlineData(0x91, 0x84, 0xEE, false)]
    [InlineData(0x2E, 0x7A, 0xE6, false)]
    [InlineData(0x4E, 0xC9, 0xB0, false)]
    public void CheckBrush_FollowsLuminance(byte red, byte green, byte blue, bool dark)
    {
        var brush = ColorPalette.CheckBrush(Color.FromRgb(red, green, blue));

        Assert.Equal(
            dark ? Color.FromArgb(0xDD, 0x11, 0x11, 0x11) : Color.FromArgb(0xDD, 0xEE, 0xEE, 0xEE),
            brush.Color
        );
    }
}
