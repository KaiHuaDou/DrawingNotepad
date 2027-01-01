using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LightBoard;

/// <summary>
/// 面板停靠的屏幕边
/// </summary>
internal enum PanelSide
{
    Left,
    Right
}

/// <summary>
/// 侧边面板的位置：停靠边与窗口中心在工作区高度中的比例
/// </summary>
internal record PanelState
{
    internal static readonly PanelState Default = new( );

    public PanelSide Side { get; init; } = PanelSide.Right;

    public double Offset { get; init; } = 0.5;

    /// <summary>
    /// 规范化：未定义的边取右边，非有限或越界的比例取默认值或限制到 0~1
    /// </summary>
    internal PanelState Normalized( )
    {
        var side = Enum.IsDefined(Side) ? Side : PanelSide.Right;
        var offset = double.IsFinite(Offset) ? Math.Clamp(Offset, 0, 1) : 0.5;
        return this with { Side = side, Offset = offset };
    }
}

/// <summary>
/// 侧边面板位置的读写；数据目录下的 panel.json，读写失败按默认位置处理
/// </summary>
internal static class PanelStateStore
{
    public static PanelState Load(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read);
            return (JsonSerializer.Deserialize(stream, PanelStateContext.Default.PanelState) ?? PanelState.Default).Normalized( );
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return PanelState.Default;
        }
        catch (Exception exception)
        {
            Log.Error(exception);
            return PanelState.Default;
        }
    }

    public static void Save(string path, PanelState state)
    {
        try
        {
            var temp = $"{path}.tmp";
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write))
            {
                JsonSerializer.Serialize(stream, state.Normalized( ), PanelStateContext.Default.PanelState);
            }

            File.Move(temp, path, true);
        }
        catch (Exception exception)
        {
            Log.Error(exception);
        }
    }
}

[JsonSourceGenerationOptions(AllowTrailingCommas = true, WriteIndented = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(PanelState))]
internal partial class PanelStateContext : JsonSerializerContext;
