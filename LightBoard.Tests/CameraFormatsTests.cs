namespace LightBoard.Tests;

// 对应：LightBoard/Camera/CameraFormats.cs
public class CameraFormatsTests
{
    [Fact]
    public void HighestFpsOnly_SameResolution_KeepsHighestFps( )
    {
        var formats = new[]
        {
            new CameraFormat(1920, 1080, 30, false),
            new CameraFormat(1920, 1080, 60, true),
            new CameraFormat(1920, 1080, 15, true),
            new CameraFormat(1280, 720, 30, true),
            new CameraFormat(1280, 720, 60, true)
        };

        var result = CameraFormats.HighestFpsOnly(formats);

        Assert.Equal(2, result.Length);
        Assert.Equal(new CameraFormat(1920, 1080, 60, true), result[0]);
        Assert.Equal(new CameraFormat(1280, 720, 60, true), result[1]);
    }

    [Fact]
    public void HighestFpsOnly_SameResolutionAndFps_PrefersMjpg( )
    {
        var formats = new[]
        {
            new CameraFormat(640, 480, 30, false),
            new CameraFormat(640, 480, 30, true)
        };

        var result = CameraFormats.HighestFpsOnly(formats);

        var format = Assert.Single(result);
        Assert.True(format.Mjpg);
    }

    [Fact]
    public void HighestFpsOnly_UnspecifiedFps_YieldsToDeclaredFps( )
    {
        var formats = new[]
        {
            new CameraFormat(640, 480, 0, false),
            new CameraFormat(640, 480, 30, true)
        };

        var result = CameraFormats.HighestFpsOnly(formats);

        var format = Assert.Single(result);
        Assert.Equal(30, format.Fps);
    }

    [Fact]
    public void HighestFpsOnly_EmptyOrInvalidFormats_ReturnsEmpty( )
    {
        Assert.Empty(CameraFormats.HighestFpsOnly([]));
        Assert.Empty(CameraFormats.HighestFpsOnly([default]));
    }
}
