using System;

namespace LightBoard.Tests;

// 对应：LightBoard/Settings/SettingsOptions.cs
public class SettingsOptionsTests
{
    [Fact]
    public void Load_SavedSvg_SelectsSvg( )
    {
        var item = Create( );
        item.Load(new LightBoardSettings { LastExportFormat = ExportFormat.Svg });

        Assert.True(item.IsSet);
        Assert.True(Option(item, "SVG").IsSelected);
        Assert.False(Option(item, "PNG").IsSelected);
    }

    [Fact]
    public void Select_Svg_AppliesSvg( )
    {
        var item = Create( );
        Option(item, "SVG").IsSelected = true;

        Assert.True(item.IsSet);
        Assert.Equal(ExportFormat.Svg, item.Apply(new LightBoardSettings( )).LastExportFormat);
    }

    [Fact]
    public void Option_Svg_SelectsSvgOnly( )
    {
        var item = Create( );
        Option(item, "SVG").IsSelected = true;

        Assert.True(Option(item, "SVG").IsSelected);
        Assert.All(item.Options.Where(option => !option.Label.Contains("SVG", StringComparison.Ordinal)),
            option => Assert.False(option.IsSelected));
    }

    [Fact]
    public void Clear_ReturnsToDefaultAndUnset( )
    {
        var item = Create( );
        Option(item, "SVG").IsSelected = true;

        item.Clear( );

        Assert.False(item.IsSet);
        Assert.True(Option(item, "PNG").IsSelected);
        Assert.Null(item.Apply(new LightBoardSettings( )).LastExportFormat);
    }

    [Fact]
    public void Load_InvalidIndex_StaysUnset( )
    {
        var item = Create( );
        item.Load(new LightBoardSettings { LastExportFormat = (ExportFormat) 99 });

        Assert.False(item.IsSet);
        Assert.True(Option(item, "PNG").IsSelected);
    }

    private static SettingsOption Option(SettingsOptions item, string label)
    {
        return item.Options.First(option => option.Label.Contains(label, StringComparison.Ordinal));
    }

    private static SettingsOptions Create( )
    {
        return new SettingsOptions(
            "格式",
            nameof(LightBoardSettings.LastExportFormat),
            ["PNG 图片", "PDF 文档", "SVG 矢量图"],
            settings => (int) settings.EffectiveExportFormat,
            settings => settings.LastExportFormat is { } format && Enum.IsDefined(format) ? (int) format : null,
            (settings, index) => settings with { LastExportFormat = index is null ? null : (ExportFormat) index.Value });
    }
}
