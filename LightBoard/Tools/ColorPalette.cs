using System;
using System.Windows.Media;

namespace LightBoard;

/// <summary>
/// 工具色板：主工具栏、选区工具条与批注栏的色块共用
/// </summary>
internal static class ColorPalette
{
    private static readonly SolidColorBrush DarkCheck = MakeBrush(0xDD, 0x11, 0x11, 0x11);
    private static readonly SolidColorBrush LightCheck = MakeBrush(0xDD, 0xEE, 0xEE, 0xEE);

    internal static readonly Color Black = Color.FromRgb(0x1E, 0x1E, 0x1E);

    internal static readonly Color White = Color.FromRgb(0xE6, 0xE6, 0xE6);

    internal static readonly Color[] All =
    [
        Black,
        White,
        Color.FromRgb(0xFF, 0x43, 0x45),
        Color.FromRgb(0xF9, 0x97, 0x39),
        Color.FromRgb(0xEC, 0xD2, 0x01),
        Color.FromRgb(0x91, 0x84, 0xEE),
        Color.FromRgb(0x2E, 0x7A, 0xE6),
        Color.FromRgb(0x4E, 0xC9, 0xB0),
    ];

    /// <summary>
    /// 按相对亮度取对钩画刷：浅色底用暗对钩
    /// </summary>
    internal static SolidColorBrush CheckBrush(Color color)
    {
        return Luminance(color) > 0.5 ? DarkCheck : LightCheck;
    }

    private static SolidColorBrush MakeBrush(byte alpha, byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromArgb(alpha, red, green, blue));
        brush.Freeze( );
        return brush;
    }

    private static double Luminance(Color color)
    {
        return 0.2126 * Linear(color.R) + 0.7152 * Linear(color.G) + 0.0722 * Linear(color.B);
    }

    private static double Linear(byte value)
    {
        var channel = value / 255.0;
        return channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }
}
