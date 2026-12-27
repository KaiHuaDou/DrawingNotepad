namespace InkCanvasNext.Tests;

/// <summary>
/// 设备压力反解：WPF 宽度倍率 1.5p + 0.25 换算成设备压力对应的压力值
/// </summary>
public class DevicePressureTests
{
    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(0.25f, 0f)]
    [InlineData(0.5f, 1f / 6f)]
    [InlineData(1f, 0.5f)]
    public void Map_UseDevicePressure(float pressure, float expected)
    {
        Assert.Equal(expected, DevicePressure.Map(pressure, true), 5);
    }

    [Fact]
    public void Map_FixedPressure( )
    {
        Assert.Equal(0.5f, DevicePressure.Map(0f, false));
        Assert.Equal(0.5f, DevicePressure.Map(0.5f, false));
        Assert.Equal(0.5f, DevicePressure.Map(1f, false));
    }

    [Fact]
    public void Map_ClampsToRange( )
    {
        Assert.Equal(0f, DevicePressure.Map(-1f, true));
        Assert.Equal(1f, DevicePressure.Map(2f, true));
    }
}
