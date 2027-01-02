using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

using Windows.Win32.Devices.HumanInterfaceDevice;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input;

using InkCanvasNext.RawInput;

namespace InkCanvasNext;

/// <summary>
/// 触摸屏 HID 输入报告解析器：按设备的预解析数据定位触点用法
/// </summary>
internal sealed unsafe class HidTouchParser : IDisposable
{
    private const ushort DigitizerPage = 0x0D;
    private const ushort GenericDesktopPage = 0x01;
    private const ushort FingerUsage = 0x22;
    private const ushort TipUsage = 0x42;
    private const ushort ConfidenceUsage = 0x47;
    private const ushort ContactIdUsage = 0x51;
    private const ushort WidthUsage = 0x48;
    private const ushort HeightUsage = 0x49;
    private const ushort XUsage = 0x30;
    private const ushort YUsage = 0x31;

    private readonly PHIDP_PREPARSED_DATA preparsed;
    private readonly HANDLE deviceHandle;
    private readonly ushort[] fingerLinks;
    private readonly RawTouchSample?[] slots;
    private readonly ushort reportLength;
    private readonly int xMin;
    private readonly int xMax;
    private readonly int xBitSize;
    private readonly int yMin;
    private readonly int yMax;
    private readonly int yBitSize;
    private bool disposed;

    private HidTouchParser(HANDLE device, PHIDP_PREPARSED_DATA preparsed)
    {
        this.preparsed = preparsed;
        deviceHandle = device;
        if (!NativeMethods.TryGetHidCaps(preparsed, out var caps))
        {
            throw new InvalidOperationException("无法读取触摸屏 HID 能力");
        }

        if (caps.UsagePage != DigitizerPage || caps.Usage != 0x04)
        {
            throw new InvalidOperationException("设备不是触摸屏顶级集合");
        }

        reportLength = caps.InputReportByteLength;
        var nodes = new HIDP_LINK_COLLECTION_NODE[caps.NumberLinkCollectionNodes];
        var nodeCount = (uint) nodes.Length;
        fixed (HIDP_LINK_COLLECTION_NODE* pNodes = nodes)
        {
            if (nodeCount > 0
                && !NativeMethods.TryGetLinkCollectionNodes(preparsed, pNodes, &nodeCount))
            {
                throw new InvalidOperationException("无法读取触摸屏 HID 集合节点");
            }
        }

        var links = new List<ushort>( );
        for (var i = 0; i < nodeCount; i++)
        {
            // 非别名节点的 LinkCollection 编号等于其在节点数组中的下标
            if (nodes[i].LinkUsagePage == DigitizerPage
                && nodes[i].LinkUsage == FingerUsage
                && !nodes[i].IsAlias)
            {
                links.Add((ushort) i);
            }
        }

        if (links.Count == 0)
        {
            throw new InvalidOperationException("触摸屏缺少手指集合");
        }

        fingerLinks = [.. links];
        slots = new RawTouchSample?[fingerLinks.Length];

        var valueCaps = new HIDP_VALUE_CAPS[caps.NumberInputValueCaps];
        var capCount = (ushort) valueCaps.Length;
        fixed (HIDP_VALUE_CAPS* pCaps = valueCaps)
        {
            if (capCount > 0
                && !NativeMethods.TryGetValueCaps(preparsed, pCaps, &capCount))
            {
                throw new InvalidOperationException("无法读取触摸屏 HID 值能力");
            }
        }

        (xMin, xMax, xBitSize) = LogicalRange(valueCaps, GenericDesktopPage, XUsage);
        (yMin, yMax, yBitSize) = LogicalRange(valueCaps, GenericDesktopPage, YUsage);
        if (xMax <= xMin || yMax <= yMin)
        {
            throw new InvalidOperationException("触摸屏缺少有效的 X/Y 逻辑量程");
        }
    }

    internal static RawTouchSample? MergeSlotSample(
        RawTouchSample? previous,
        bool readButtons,
        bool tip,
        RawTouchSample? sample)
    {
        if (!readButtons || (tip && sample is null))
        {
            return previous;
        }

        return tip ? sample : null;
    }

    internal static RawTouchSample[] CollectActiveContacts(RawTouchSample?[] slots)
    {
        var result = new List<RawTouchSample>(slots.Length);
        foreach (var slot in slots)
        {
            if (slot is not { } sample)
            {
                continue;
            }

            var duplicate = false;
            foreach (var existing in result)
            {
                if (existing.ContactId == sample.ContactId)
                {
                    duplicate = true;
                    break;
                }
            }

            if (!duplicate)
            {
                result.Add(sample);
            }
        }

        return [.. result];
    }

    internal static int ToSignedValue(uint raw, int bitSize)
    {
        return bitSize is <= 0 or >= 32
            ? unchecked((int) raw)
            : (int) (raw << (32 - bitSize)) >> (32 - bitSize);
    }

    internal static HidTouchParser? TryCreate(HANDLE device)
    {
        if (!NativeMethods.TryGetPreparsedDataSize(device, out var size))
        {
            return null;
        }

        var buffer = NativeMemory.Alloc(size);
        try
        {
            if (!NativeMethods.TryGetPreparsedData(device, buffer, size))
            {
                return null;
            }

            return new HidTouchParser(device, new PHIDP_PREPARSED_DATA((nint) buffer));
        }
        catch (InvalidOperationException)
        {
            NativeMemory.Free(buffer);
            return null;
        }
    }

    internal bool TryParse(nint device, byte[] report, uint length, long timestamp, out RawTouchFrame frame)
    {
        frame = default;
        if (disposed || fingerLinks.Length == 0 || length < reportLength || report.Length < reportLength)
        {
            return false;
        }

        var screen = NativeMethods.GetDeviceDisplayRect(deviceHandle);
        fixed (byte* pReport = report)
        {
            var pstr = new PSTR(pReport);
            var anyLinkInReport = false;
            Span<ushort> usages = stackalloc ushort[32];
            for (var slot = 0; slot < fingerLinks.Length; slot++)
            {
                var link = fingerLinks[slot];
                var status = NativeMethods.GetUsages(
                    preparsed,
                    pstr,
                    reportLength,
                    DigitizerPage,
                    link,
                    usages,
                    out var count);
                var readButtons = status == NativeMethods.HidpStatusSuccess;
                var tip = false;
                RawTouchSample? next = null;
                if (readButtons)
                {
                    anyLinkInReport = true;
                    var active = usages[..(int) count];
                    tip = active.Contains(TipUsage);
                    if (tip
                        && TryRead(preparsed, pstr, reportLength, link, DigitizerPage, ContactIdUsage, out var id)
                        && TryRead(preparsed, pstr, reportLength, link, GenericDesktopPage, XUsage, out var x)
                        && TryRead(preparsed, pstr, reportLength, link, GenericDesktopPage, YUsage, out var y))
                    {
                        TryRead(preparsed, pstr, reportLength, link, DigitizerPage, WidthUsage, out var width);
                        TryRead(preparsed, pstr, reportLength, link, DigitizerPage, HeightUsage, out var height);
                        next = new RawTouchSample(
                            (int) id,
                            Normalize(ToSignedValue(x, xBitSize), xMin, xMax, screen.X, screen.Width),
                            Normalize(ToSignedValue(y, yBitSize), yMin, yMax, screen.Y, screen.Height),
                            Scale(width, xMin, xMax, screen.Width),
                            Scale(height, yMin, yMax, screen.Height),
                            tip,
                            active.Contains(ConfidenceUsage),
                            timestamp);
                    }
                }

                slots[slot] = MergeSlotSample(slots[slot], readButtons, tip, next);
            }

            if (!anyLinkInReport)
            {
                return false;
            }

            frame = new RawTouchFrame(device, timestamp, CollectActiveContacts(slots));
            return true;
        }
    }

    public void Dispose( )
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        NativeMemory.Free((void*) preparsed.Value);
    }

    private static (int Min, int Max, int BitSize) LogicalRange(HIDP_VALUE_CAPS[] caps, ushort page, ushort usage)
    {
        foreach (var cap in caps)
        {
            if (cap.UsagePage == page && !cap.IsRange && cap.Anonymous.NotRange.Usage == usage)
            {
                return (cap.LogicalMin, cap.LogicalMax, cap.BitSize);
            }
        }

        return (0, 0, 0);
    }

    private static double Normalize(int value, int min, int max, double origin, double extent)
    {
        return max > min
            ? origin + ((double) value - min) * extent / (max - min)
            : value;
    }

    private static double Scale(uint value, int min, int max, double extent)
    {
        return max > min
            ? Math.Max(0.0, (double) value * extent / (max - min))
            : value;
    }

    private static bool TryRead(
        PHIDP_PREPARSED_DATA preparsed,
        PSTR report,
        uint length,
        ushort link,
        ushort page,
        ushort usage,
        out uint value)
    {
        return NativeMethods.TryGetUsageValue(preparsed, report, length, page, link, usage, out value);
    }
}
