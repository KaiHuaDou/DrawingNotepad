using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 触摸屏 HID 报告中的单个触点采样，坐标为虚拟屏幕物理像素
/// </summary>
internal readonly record struct RawTouchSample(
    int ContactId,
    double X,
    double Y,
    double Width,
    double Height,
    bool Tip,
    bool Confidence,
    long Timestamp)
{
    internal Point Position => new(X, Y);

    internal Size BoundsSize => new(
        Width > 0 ? Width : 1,
        Height > 0 ? Height : 1);
}

/// <summary>
/// 一次 HID 输入报告解出的全部触点
/// </summary>
internal readonly record struct RawTouchFrame(nint Device, long Timestamp, RawTouchSample[] Contacts);

/// <summary>
/// 跨设备区分触点的键
/// </summary>
internal readonly record struct RawContactKey(nint Device, int ContactId);
