namespace LightBoard;

/// <summary>
/// 一次导出的参数；Path 对 PNG 与 SVG 是目标文件夹，对 PDF 是目标文件
/// </summary>
internal readonly record struct ExportOptions(ExportFormat Format, int Scale, string Path)
{
    /// <summary>
    /// 用户指定的导出目录，Path 的父目录
    /// </summary>
    internal string Directory => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;

    /// <summary>
    /// 实际写入的位置，PDF 是文件，PNG 与 SVG 是文件夹
    /// </summary>
    internal string Target => Format == ExportFormat.Pdf ? Directory : Path;
}
