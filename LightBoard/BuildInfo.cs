using System;
using System.Reflection;
using System.Runtime.InteropServices;

using ProcessArchitecture = System.Runtime.InteropServices.Architecture;

namespace LightBoard;

internal static class BuildInfo
{
    private const int ShortHashLength = 7;

    private static readonly AssemblyMetadataAttribute[] Metadata =
        [.. typeof(BuildInfo).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>( )];

    private static readonly string Informational =
        typeof(BuildInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>( )?.InformationalVersion ?? string.Empty;

    static BuildInfo( )
    {
        var plus = Informational.IndexOf('+');
        var version = plus < 0 ? Informational : Informational[..plus];
        Version = version.Length > 0 ? version : typeof(BuildInfo).Assembly.GetName( ).Version?.ToString(3) ?? "0.0.0";

        // 源码链接把提交号接在版本后（1.3.0+<哈希>），源码目录没有仓库时为空
        if (plus < 0)
        {
            Commit = "未知";
        }
        else
        {
            var hash = Informational[(plus + 1)..];
            Commit = hash[..Math.Min(hash.Length, ShortHashLength)];
        }

        foreach (var metadata in Metadata)
        {
            if (metadata.Key == "WithOpenCv")
            {
                WithOpenCv = bool.TryParse(metadata.Value, out var withOpenCv) && withOpenCv;
            }
            else if (metadata.Key == "SelfContained")
            {
                SelfContained = bool.TryParse(metadata.Value, out var selfContained) && selfContained;
            }
        }

        Architecture = RuntimeInformation.ProcessArchitecture switch
        {
            ProcessArchitecture.X64 => "x64",
            ProcessArchitecture.Arm64 => "arm64",
            var architecture => architecture.ToString( ),
        };
    }

    public static string Version { get; }
    public static string Commit { get; }
    public static bool WithOpenCv { get; }
    public static bool SelfContained { get; }
    public static string Architecture { get; }
}
