using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

using LightBoard.External;

namespace LightBoard;

/// <summary>
/// 从运行对象表找正在运行的 PowerPoint 实例
/// </summary>
internal static class PowerPointInstance
{
    /// <summary>
    /// 取运行中的 PowerPoint 的 Application 对象；没有实例时返回 null
    /// </summary>
    public static object? Find( )
    {
        try
        {
            if (NativeMethods.GetRunningObject("PowerPoint.Application") is { } direct)
            {
                return direct;
            }
        }
        catch (COMException) { }

        // PowerPoint 通常只把打开的演示文稿登记进运行对象表，Application 要从文稿反查
        foreach (var document in NativeMethods.GetRunningObjects(Matches))
        {
            object? owner = null;
            try
            {
                owner = document.GetType( ).InvokeMember(
                    "Application",
                    BindingFlags.GetProperty,
                    null,
                    document,
                    null,
                    CultureInfo.InvariantCulture);
            }
            catch (Exception e) when (e is COMException or TargetInvocationException or MissingMethodException)
            {
            }
            finally
            {
                _ = Marshal.ReleaseComObject(document);
            }

            if (owner is not null)
            {
                return owner;
            }
        }

        return null;
    }

    private static bool Matches(string name)
    {
        var extension = Path.GetExtension(name);
        return extension.Equals(".pptx", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".pptm", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppt", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppsx", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".ppsm", StringComparison.OrdinalIgnoreCase)
            || extension.Equals(".pps", StringComparison.OrdinalIgnoreCase);
    }
}
