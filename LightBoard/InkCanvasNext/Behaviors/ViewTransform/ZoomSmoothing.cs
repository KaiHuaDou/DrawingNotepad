using System;

namespace InkCanvasNext;

internal static class ZoomSmoothing
{
    /// <summary>
    /// 双指缩放的指距比映射：微小变化被抑制，变化越大越接近原比例
    /// </summary>
    /// <param name="ratio">当前指距与基线指距之比，须大于 0</param>
    /// <param name="lag">最大乘性滞后，大于 0；为 0 时按原比例输出</param>
    internal static double Smooth(double ratio, double lag)
    {
        if (lag <= 0)
        {
            return ratio;
        }

        var z = Math.Log(ratio);
        return Math.Exp(z - lag * Math.Tanh(z / lag));
    }
}
