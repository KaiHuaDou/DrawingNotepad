using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

using LightBoard.External;

namespace LightBoard;

/// <summary>
/// 从运行对象表查找 PowerPoint 的结果；无法读取运行对象表时 <see cref="RunningObjects"/> 为 -1
/// </summary>
/// <param name="Application">找到的 Application 对象，没有时为 null</param>
/// <param name="RunningObjects">运行对象表枚举到的条目总数</param>
/// <param name="Failure">读取 COM 属性失败的说明，没有失败时为 null</param>
internal sealed record PowerPointLookup(object? Application, int RunningObjects, string? Failure);

/// <summary>
/// 从运行对象表找正在运行的 PowerPoint 实例
/// </summary>
internal static class PowerPointInstance
{
    /// <summary>
    /// 取运行中的 PowerPoint 的 Application 对象
    /// </summary>
    public static PowerPointLookup Find( )
    {
        string? failure = null;

        try
        {
            if (NativeMethods.GetRunningObject("PowerPoint.Application") is { } direct)
            {
                return new PowerPointLookup(direct, 0, null);
            }
        }
        catch (COMException e)
        {
            failure = Describe(e);
        }

        // PowerPoint 通常只把打开的演示文稿登记进运行对象表，Application 要从文稿反查
        var documents = NativeMethods.GetRunningObjects(Matches, out var runningObjects);
        foreach (var document in documents)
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
                failure = Describe(e);
            }
            finally
            {
                _ = Marshal.ReleaseComObject(document);
            }

            if (owner is not null)
            {
                return new PowerPointLookup(owner, runningObjects, null);
            }
        }

        return new PowerPointLookup(null, runningObjects, failure);
    }

    private static string Describe(Exception e)
    {
        var cause = e is TargetInvocationException { InnerException: { } inner } ? inner : e;
        return $"{cause.Message}（0x{cause.HResult:X8}）";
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
