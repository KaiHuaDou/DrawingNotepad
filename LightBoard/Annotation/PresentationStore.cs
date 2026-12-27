using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Ink;

namespace LightBoard;

internal sealed class PresentationManifest(int version, string presentation, int slideCount, DateTime savedAt)
{
    public int Version { get; set; } = version;
    public string Presentation { get; set; } = presentation;
    public int SlideCount { get; set; } = slideCount;
    public DateTime SavedAt { get; set; } = savedAt;
}

/// <summary>
/// .lbp 旁挂批注文件的读写；文件按演示文稿路径与修改时间区分，源文件移动或改动后旧批注失效
/// </summary>
internal static class PresentationStore
{
    internal const int CurrentVersion = 1;

    private const string Manifest = "manifest.json";

    private const string SlidePrefix = "slides/";

    private static readonly string FolderPath = Path.Join(App.DataPath, "annotations");

    /// <summary>
    /// 演示文稿对应的批注文件路径
    /// </summary>
    public static string PathFor(string presentationPath)
    {
        var key = Hash(presentationPath);
        return Path.Join(FolderPath, key + ".lbp");
    }

    /// <summary>
    /// 读取批注；文件缺失或损坏时返回 null
    /// </summary>
    public static IReadOnlyList<StrokeCollection>? Load(string presentationPath, int slideCount)
    {
        var path = PathFor(presentationPath);
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            using var zip = ZipFile.OpenRead(path);

            var manifestEntry = zip.GetEntry(Manifest);
            if (manifestEntry is null || ReadVersion(manifestEntry) > CurrentVersion)
            {
                return null;
            }

            var slides = new List<StrokeCollection>(slideCount);
            for (var i = 0; i < slideCount; i++)
            {
                var entry = zip.GetEntry($"{SlidePrefix}{i + 1:D4}.isf");
                slides.Add(entry is null ? [] : ReadStrokes(entry));
            }

            return slides;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            App.LogMessage($"放映批注：读取批注文件失败：{e.Message}（0x{e.HResult:X8}）");
            return null;
        }
    }

    public static void Save(string presentationPath, IReadOnlyList<StrokeCollection> slides)
    {
        var path = PathFor(presentationPath);
        Directory.CreateDirectory(FolderPath);

        var tempPath = $"{path}.tmp";

        try
        {
            // 归档必须在改名之前关闭，否则临时文件句柄仍被占用
            using (var zip = ZipFile.Open(tempPath, ZipArchiveMode.Create))
            {
                var manifest = new PresentationManifest(CurrentVersion, presentationPath, slides.Count, DateTime.Now);

                var manifestEntry = zip.CreateEntry(Manifest);
                // 流必须在后续 CreateEntry 之前关闭，ZipArchive 不允许多个条目同时处于打开状态
                using (var manifestStream = manifestEntry.Open( ))
                {
                    JsonSerializer.Serialize(manifestStream, manifest, PresentationSerializerContext.Default.PresentationManifest);
                }

                for (var i = 0; i < slides.Count; i++)
                {
                    var entry = zip.CreateEntry($"{SlidePrefix}{i + 1:D4}.isf");
                    using var stream = entry.Open( );
                    slides[i].Save(stream, true);
                }
            }

            File.Move(tempPath, path, overwrite: true);
        }
        catch
        {
            try
            {
                File.Delete(tempPath);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                App.LogMessage($"放映批注：删除批注临时文件失败：{e.Message}（0x{e.HResult:X8}）");
            }

            throw;
        }
    }

    /// <summary>
    /// 删除批注文件；不存在时忽略
    /// </summary>
    public static void Delete(string presentationPath)
    {
        try
        {
            File.Delete(PathFor(presentationPath));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            App.LogMessage($"放映批注：删除批注文件失败：{e.Message}（0x{e.HResult:X8}）");
        }
    }

    private static int ReadVersion(ZipArchiveEntry entry)
    {
        using var stream = entry.Open( );
        var manifest = JsonSerializer.Deserialize(stream, PresentationSerializerContext.Default.PresentationManifest);
        return manifest?.Version ?? 0;
    }

    // ZIP 条目流不可 seek，且 Read 会在 deflate 块边界返回短块；WPF 对非 seekable 流
    // 按"读到短块即停"拷贝，超过一个缓冲区的数据会被静默截断。必须先完整转入可 seek 的流
    private static StrokeCollection ReadStrokes(ZipArchiveEntry entry)
    {
        using var stream = entry.Open( );
        using var buffer = new MemoryStream( );
        stream.CopyTo(buffer);
        buffer.Position = 0;
        return [with(buffer)];
    }

    // 路径、长度与最后写入时间一起参与哈希：文件改动后不会串用旧批注；文件读不到时退回只用路径
    private static string Hash(string presentationPath)
    {
        using var buffer = new MemoryStream( );
        using (var writer = new BinaryWriter(buffer, Encoding.UTF8, leaveOpen: true))
        {
            // 路径大小写不敏感，同一文件的不同写法要落到同一个哈希
            writer.Write(presentationPath.ToUpperInvariant( ));

            try
            {
                var file = new FileInfo(presentationPath);
                writer.Write(file.Exists ? file.Length : 0L);
                writer.Write(file.Exists ? file.LastWriteTimeUtc.Ticks : 0L);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                App.LogMessage($"放映批注：读取演示文稿信息失败：{e.Message}（0x{e.HResult:X8}）");
                writer.Write(0L);
                writer.Write(0L);
            }
        }

        return Convert.ToHexString(SHA256.HashData(buffer.ToArray( )), 0, 16);
    }
}

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(PresentationManifest))]
internal sealed partial class PresentationSerializerContext : JsonSerializerContext;
