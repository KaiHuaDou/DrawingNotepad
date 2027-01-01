using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com;

namespace LightBoard.External;

// PowerPoint 旋转对象表中的 COM 对象
internal static partial class NativeMethods
{
    /// <summary>
    /// 取运行对象表中以程序标识的类名字象注册的 COM 对象，没有时返回 null
    /// </summary>
    /// <param name="progId">程序标识，如 PowerPoint.Application</param>
    public static object? GetRunningObject(string progId)
    {
        if (PInvoke.CLSIDFromProgID(progId, out var clsid).Failed)
        {
            return null;
        }

        var target = "!" + clsid.ToString("B").ToUpperInvariant( );
        var found = GetRunningObjects(name => string.Equals(name, target, StringComparison.OrdinalIgnoreCase), out _);

        var value = found.Count > 0 ? found[0] : null;

        for (var i = 1; i < found.Count; i++)
        {
            _ = Marshal.ReleaseComObject(found[i]);
        }

        return value;
    }

    /// <summary>
    /// 枚举运行对象表，返回名字满足 <paramref name="match"/> 的 COM 对象；返回的对象由调用方接管
    /// </summary>
    /// <param name="match">条目名称匹配条件</param>
    /// <param name="enumerated">枚举到的条目总数，无法读取运行对象表时为 -1</param>
    public static unsafe List<object> GetRunningObjects(Func<string, bool> match, out int enumerated)
    {
        var found = new List<object>( );
        enumerated = -1;

        if (PInvoke.GetRunningObjectTable(0, out var table).Failed || table is null)
        {
            return found;
        }

        IBindCtx? context = null;
        IEnumMoniker? monikers = null;
        try
        {
            table.EnumRunning(out monikers);

            _ = PInvoke.CreateBindCtx(0, out context);

            var items = new IMoniker[1];
            var count = 0;

            // 一次只取一个，S_FALSE 即枚举到底
            while (monikers.Next(1, items, null) == 0)
            {
                count++;
                var moniker = items[0];
                try
                {
                    var name = GetMonikerName(moniker, context);
                    if (name is null || !match(name))
                    {
                        continue;
                    }

                    object? value = null;
                    try
                    {
                        table.GetObject(moniker, out value);
                    }
                    catch (Exception e) when (e is COMException or InvalidCastException)
                    {
                        Log.Warning($"放映批注：读取运行对象 {name} 失败：{e.Message}（0x{e.HResult:X8}）");
                        continue;
                    }

                    if (value is not null)
                    {
                        found.Add(value);
                    }
                }
                finally
                {
                    _ = Marshal.ReleaseComObject(moniker);
                }
            }

            enumerated = count;
        }
        finally
        {
            if (monikers is not null)
            {
                _ = Marshal.ReleaseComObject(monikers);
            }

            if (context is not null)
            {
                _ = Marshal.ReleaseComObject(context);
            }

            _ = Marshal.ReleaseComObject(table);
        }

        return found;
    }

    private static unsafe string? GetMonikerName(IMoniker moniker, IBindCtx? context)
    {
        PWSTR raw;
        moniker.GetDisplayName(context, null, &raw);
        if (raw.Value is null)
        {
            return null;
        }

        var name = raw.ToString( );
        Marshal.FreeCoTaskMem((IntPtr) raw.Value);
        return name;
    }
}
