namespace LightBoard.Tests;

public class ExportOptionsTests
{
    [Theory]
    [InlineData(ExportFormat.Png, @"D:\out\会议记录", @"D:\out")]
    [InlineData(ExportFormat.Svg, @"D:\out\会议记录", @"D:\out")]
    [InlineData(ExportFormat.Pdf, @"D:\out\会议记录.pdf", @"D:\out")]
    public void Directory_WithName_ReturnsChosenDirectory(ExportFormat format, string path, string expected)
    {
        var options = new ExportOptions(format, 100, path);

        Assert.Equal(expected, options.Directory);
    }

    [Theory]
    [InlineData(ExportFormat.Png, @"D:\out\会议记录", @"D:\out\会议记录")]
    [InlineData(ExportFormat.Svg, @"D:\out\会议记录", @"D:\out\会议记录")]
    [InlineData(ExportFormat.Pdf, @"D:\out\会议记录.pdf", @"D:\out")]
    public void Target_WithName_ReturnsWrittenLocation(ExportFormat format, string path, string expected)
    {
        var options = new ExportOptions(format, 100, path);

        Assert.Equal(expected, options.Target);
    }
}
