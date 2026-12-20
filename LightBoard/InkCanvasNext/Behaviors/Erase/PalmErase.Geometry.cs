using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 手掌几何：视口质心、内容质心、包围盒、分档直径、簇成员签名
/// </summary>
internal readonly record struct PalmGeometry(
    Point Center,
    Point CanvasCenter,
    double Width,
    double Height,
    double Diagonal,
    double AreaDiameter,
    double EnvelopeDiameter,
    double RawDiameter,
    int ClusterSignature)
{
    private const double DiagonalTier1 = 300;
    private const double DiagonalTier1Ratio = 1.5;
    private const double DiagonalTier2 = 720;
    private const double DiagonalTier2Ratio = 2.2;
    private const double DiagonalTier3 = 1000;
    private const double DiagonalTier3Ratio = 2.85;
    private const double DiagonalFallbackRatio = 3.5;

    /// <summary>
    /// 手掌簇的包围盒，尺寸参与边界计算
    /// </summary>
    internal static (double Width, double Height) Box(IReadOnlyList<TouchContact> contacts)
    {
        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;

        foreach (var contact in contacts)
        {
            var halfWidth = contact.Size.Width / 2;
            var halfHeight = contact.Size.Height / 2;
            minX = Math.Min(minX, contact.Position.X - halfWidth);
            maxX = Math.Max(maxX, contact.Position.X + halfWidth);
            minY = Math.Min(minY, contact.Position.Y - halfHeight);
            maxY = Math.Max(maxY, contact.Position.Y + halfHeight);
        }

        return (maxX - minX, maxY - minY);
    }

    /// <summary>
    /// 接触区域对角线分档：300 以下 1.5，720 以上逐档放大
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static double RatioFor(double diagonal)
    {
        return diagonal switch
        {
            < DiagonalTier1 => DiagonalTier1Ratio,
            < DiagonalTier2 => DiagonalTier2Ratio,
            < DiagonalTier3 => DiagonalTier3Ratio,
            _ => DiagonalFallbackRatio,
        };
    }
}
