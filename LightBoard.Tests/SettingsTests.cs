using System.Text.Json;

namespace LightBoard.Tests;

public class SettingsTests
{
    [Fact]
    public void RoundTrip_KeepsOnlySetValues( )
    {
        var data = new LightBoardSettings
        {
            EdgeScrollTopThreshold = 64,
            PalmEraseFingers = 4,
            EraserDiameter = 80,
            EraserMinLogicalDiameter = 2,
            ToolbarScale = 1.25
        };

        var json = JsonSerializer.Serialize(data, SettingsSerializerContext.Default.LightBoardSettings);
        var roundTrip = JsonSerializer.Deserialize(json, SettingsSerializerContext.Default.LightBoardSettings);

        Assert.Equal(data, roundTrip);
        Assert.Equal(5, JsonElement.Parse(json).EnumerateObject( ).Count( ));

        // 投影成员不进设置文件
        Assert.DoesNotContain("Effective", json);
    }

    [Fact]
    public void EmptySettings_WritesEmptyObject( )
    {
        var json = JsonSerializer.Serialize(new LightBoardSettings( ), SettingsSerializerContext.Default.LightBoardSettings);

        Assert.Equal("{}", json.Trim( ));
    }

    [Fact]
    public void OnlySetValues_Written( )
    {
        var json = JsonSerializer.Serialize(
            new LightBoardSettings { SmoothZoom = false, MaxHistoryCount = 50, SelectionDragMode = InkCanvasNext.SelectionDragMode.Rectangle },
            SettingsSerializerContext.Default.LightBoardSettings);

        Assert.Contains("\"SmoothZoom\": false", json);
        Assert.Contains("\"MaxHistoryCount\": 50", json);
        Assert.Contains("\"SelectionDragMode\": \"Rectangle\"", json);
        Assert.Equal(3, JsonElement.Parse(json).EnumerateObject( ).Count( ));
    }

    [Fact]
    public void Deserialize_MissingFields_FollowDefaults( )
    {
        var data = JsonSerializer.Deserialize("""{"EdgeScrollHint": false}""", SettingsSerializerContext.Default.LightBoardSettings);

        Assert.NotNull(data);
        Assert.False(data.EffectiveEdgeScrollHint);
        Assert.Null(data.SmoothZoom);
        Assert.True(data.EffectiveSmoothZoom);
        Assert.True(data.EffectiveMultiDrawFromDrawOnly);
        Assert.True(data.EffectiveShapeDrawFocus);
        Assert.True(data.EffectiveShapeDrawCenter);
        Assert.True(data.EffectiveShapeDrawAsymptote);
        Assert.True(data.EffectiveShapeDrawCylinderBaseCenter);
        Assert.True(data.EffectiveShapeDrawConeBaseCenter);
        Assert.True(data.EffectiveShapeCylinderDashed);
        Assert.True(data.EffectiveShapeConeDashed);
        Assert.True(data.EffectiveShapeCubeDashed);
        Assert.Equal(SettingsLimits.FitToCurveDefault, data.EffectiveFitToCurve);
        Assert.True(data.EffectiveTaper);
        Assert.Equal(InkCanvasNext.TaperParameters.PointsDefault, data.EffectiveTaperPoints);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.LaserLifetimeDefault, data.EffectiveLaserLifetime);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.EdgeScrollTopDefault, data.EffectiveEdgeScrollTopThreshold);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.EdgeScrollBottomDefault, data.EffectiveEdgeScrollBottomThreshold);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.EdgeScrollLeftDefault, data.EffectiveEdgeScrollLeftThreshold);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.EdgeScrollRightDefault, data.EffectiveEdgeScrollRightThreshold);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.PalmEraseFingersDefault, data.EffectivePalmEraseFingers);
        Assert.Equal(InkCanvasNext.EraserParameters.DiameterDefault, data.EffectiveEraserDiameter);
        Assert.Equal(InkCanvasNext.EraserParameters.PalmExtraDefault, data.EffectiveEraserPalmExtra);
        Assert.Equal(InkCanvasNext.EraserParameters.MinLogicalDiameterDefault, data.EffectiveEraserMinLogicalDiameter);
        Assert.Equal(InkCanvasNext.EraserParameters.RebuildThresholdDefault, data.EffectiveEraserRebuildThreshold);
        Assert.Equal(LightBoardSettings.ToolbarScaleDefault, data.EffectiveToolbarScale);
        Assert.False(data.EffectiveToolAutoRevert);
        Assert.Equal(SettingsLimits.ToolAutoRevertCountDefault, data.EffectiveToolAutoRevertCount);
        Assert.True(data.EffectiveShowRevertCount);
        Assert.True(data.EffectiveShowEraseStrokeButton);
        Assert.True(data.EffectivePenUseDevicePressure);
        Assert.True(data.EffectivePenHoverCursor);
        Assert.True(data.EffectivePenBarrelErase);
        Assert.Equal(ExportFormat.Png, data.EffectiveExportFormat);
        Assert.Equal(SettingsLimits.ExportScaleDefault, data.EffectiveExportScale);
        Assert.Equal("", data.EffectiveExportPath);
        Assert.True(data.EffectiveHideInkInScreenPassthrough);
        Assert.True(data.EffectiveHideInkInSlideShowPassthrough);
        Assert.False(data.EffectiveScreenAnnotationDisableViewTransform);
        Assert.False(data.EffectiveSlideShowAnnotationDisableViewTransform);
        Assert.False(data.EffectiveCameraHighestFpsOnly);
    }

    [Fact]
    public void CreateCanvasOptions_MapsAllFields( )
    {
        var data = new LightBoardSettings
        {
            EdgeScrollHint = false,
            EdgeScrollTopThreshold = 65,
            EdgeScrollBottomThreshold = 193,
            EdgeScrollLeftThreshold = 65,
            EdgeScrollRightThreshold = 97,
            TouchDisplacementThreshold = 21,
            PanZoomDisplaceThreshold = 31,
            PinchLockDistance = 25,
            SmoothZoom = false,
            MultiDrawFromDrawOnly = false,
            ShapeDrawFocus = false,
            ShapeDrawCenter = false,
            ShapeDrawAsymptote = false,
            ShapeDrawCylinderBaseCenter = false,
            ShapeDrawConeBaseCenter = false,
            ShapeCylinderDashed = false,
            ShapeConeDashed = false,
            ShapeCubeDashed = false,
            Taper = false,
            TaperPoints = 9,
            LaserLifetime = 4,
            MaxHistoryCount = 201,
            PalmEraseFingers = 4,
            EraserDiameter = 80,
            EraserPalmExtra = 12,
            EraserMinLogicalDiameter = 2,
            EraserRebuildThreshold = 0.25,
            PenUseDevicePressure = false,
            PenHoverCursor = false,
            PenBarrelErase = false
        };

        var options = data.CreateCanvasOptions( );

        Assert.Equal(4, options.PalmEraseFingers);
        Assert.Equal(21, options.TouchDisplacementThreshold);
        Assert.Equal(31, options.PanZoomDisplaceThreshold);
        Assert.Equal(25, options.PinchLockDistance);
        Assert.False(options.SmoothZoom);
        Assert.False(options.MultiDrawFromDrawOnly);
        Assert.False(options.ShapeDrawFocus);
        Assert.False(options.ShapeDrawCenter);
        Assert.False(options.ShapeDrawAsymptote);
        Assert.False(options.ShapeDrawCylinderBaseCenter);
        Assert.False(options.ShapeDrawConeBaseCenter);
        Assert.False(options.ShapeCylinderDashed);
        Assert.False(options.ShapeConeDashed);
        Assert.False(options.ShapeCubeDashed);
        Assert.False(options.Taper.Enabled);
        Assert.Equal(9, options.Taper.Points);
        Assert.Equal(4, options.LaserLifetime);
        Assert.Equal(0, options.EdgeScrollTopThreshold);
        Assert.Equal(0, options.EdgeScrollBottomThreshold);
        Assert.Equal(0, options.EdgeScrollLeftThreshold);
        Assert.Equal(0, options.EdgeScrollRightThreshold);
        Assert.Equal(201, options.MaxHistoryCount);
        Assert.Equal(80, options.Eraser.Diameter);
        Assert.Equal(12, options.Eraser.PalmExtra);
        Assert.Equal(2, options.Eraser.MinLogicalDiameter);
        Assert.Equal(0.25, options.Eraser.RebuildThreshold);
        Assert.False(options.Pen.UseDevicePressure);
        Assert.False(options.Pen.HoverCursor);
        Assert.False(options.Pen.BarrelErase);

        var enabled = (data with { EdgeScrollHint = true }).CreateCanvasOptions( );

        Assert.Equal(65, enabled.EdgeScrollTopThreshold);
        Assert.Equal(193, enabled.EdgeScrollBottomThreshold);
        Assert.Equal(65, enabled.EdgeScrollLeftThreshold);
        Assert.Equal(97, enabled.EdgeScrollRightThreshold);
    }

    [Fact]
    public void OutOfRangeValues_ClampedByConsumers( )
    {
        var data = new LightBoardSettings
        {
            EdgeScrollTopThreshold = -5,
            EdgeScrollBottomThreshold = 5000,
            TouchDisplacementThreshold = 0,
            TaperPoints = 0,
            MaxHistoryCount = 5000,
            PalmEraseFingers = 9,
            EraserDiameter = 0,
            EraserPalmExtra = -3,
            EraserMinLogicalDiameter = 0,
            EraserRebuildThreshold = 99,
            ToolbarScale = 0,
            SwitchOutProcessName = "   ",
            SelectionDragMode = (InkCanvasNext.SelectionDragMode) 99,
            LastExportFormat = (ExportFormat) 99,
            LastExportScale = 75
        };

        var options = data.CreateCanvasOptions( );

        Assert.Equal(0, options.EdgeScrollTopThreshold);
        Assert.Equal(1000, options.EdgeScrollBottomThreshold);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.GestureMin, options.TouchDisplacementThreshold);
        Assert.Equal(InkCanvasNext.TaperParameters.PointsMin, options.Taper.Points);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.MaxHistoryCountMax, options.MaxHistoryCount);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.PalmEraseFingersMax, options.PalmEraseFingers);
        Assert.Equal(InkCanvasNext.EraserParameters.DiameterMin, options.Eraser.Diameter);
        Assert.Equal(InkCanvasNext.EraserParameters.PalmExtraMin, options.Eraser.PalmExtra);
        Assert.Equal(InkCanvasNext.EraserParameters.MinLogicalDiameterMin, options.Eraser.MinLogicalDiameter);
        Assert.Equal(InkCanvasNext.EraserParameters.RebuildThresholdMax, options.Eraser.RebuildThreshold);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.SelectionDragModeDefault, options.SelectionDragMode);
        Assert.Equal(0, (data with { MaxHistoryCount = 0 }).CreateCanvasOptions( ).MaxHistoryCount);
        Assert.Equal(SettingsLimits.ToolbarScaleMin, data.EffectiveToolbarScale);
        Assert.Equal(1.5, (data with { ToolbarScale = 99 }).EffectiveToolbarScale);
        Assert.Equal(SettingsLimits.SwitchOutProcessDefault, data.EffectiveSwitchOutProcess);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.SelectionDragModeDefault, data.EffectiveSelectionDragMode);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.PalmEraseFingersMax, data.EffectivePalmEraseFingers);
        Assert.Equal(ExportFormat.Png, data.EffectiveExportFormat);
        Assert.Equal(SettingsLimits.ExportScaleDefault, data.EffectiveExportScale);
    }

    [Fact]
    public void ToolAutoRevertCount_OutOfRange_Clamped( )
    {
        Assert.Equal(SettingsLimits.ToolAutoRevertCountMax, new LightBoardSettings { ToolAutoRevertCount = 99 }.EffectiveToolAutoRevertCount);
        Assert.Equal(SettingsLimits.ToolAutoRevertCountMin, new LightBoardSettings { ToolAutoRevertCount = 0 }.EffectiveToolAutoRevertCount);
        Assert.Equal(SettingsLimits.ToolAutoRevertCountDefault, new LightBoardSettings( ).EffectiveToolAutoRevertCount);
    }

    [Fact]
    public void RecoveryInterval_OutOfRange_Clamped( )
    {
        Assert.Equal(TimeSpan.FromSeconds(SettingsLimits.RecoveryIntervalMax), new LightBoardSettings { RecoveryIntervalSeconds = 999 }.EffectiveRecoveryInterval);
        Assert.Equal(TimeSpan.FromSeconds(SettingsLimits.RecoveryIntervalMin), new LightBoardSettings { RecoveryIntervalSeconds = 0 }.EffectiveRecoveryInterval);
        Assert.Equal(TimeSpan.FromSeconds(SettingsLimits.RecoveryIntervalDefault), new LightBoardSettings( ).EffectiveRecoveryInterval);
    }

    [Fact]
    public void LaserLifetime_OutOfRange_Clamped( )
    {
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.LaserLifetimeDefault, new LightBoardSettings( ).EffectiveLaserLifetime);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.LaserLifetimeMin, new LightBoardSettings { LaserLifetime = 0.1 }.EffectiveLaserLifetime);
        Assert.Equal(InkCanvasNext.InkCanvasNextOptions.LaserLifetimeMax, new LightBoardSettings { LaserLifetime = 100 }.EffectiveLaserLifetime);
    }

    [Fact]
    public void SettingsJson_MissingSelectionDragMode_StaysUnset( )
    {
        var settings = JsonSerializer.Deserialize("{}", SettingsSerializerContext.Default.LightBoardSettings);

        Assert.Null(settings!.SelectionDragMode);
        Assert.Equal(InkCanvasNext.SelectionDragMode.Lasso, settings.EffectiveSelectionDragMode);
    }

    [Fact]
    public void StartupSurface_InvalidValue_FallsBackToBoard( )
    {
        Assert.Equal(StartupSurface.Board, new LightBoardSettings( ).EffectiveStartupSurface);
        Assert.Equal(StartupSurface.Board, new LightBoardSettings { StartupSurface = (StartupSurface) 99 }.EffectiveStartupSurface);
        Assert.Equal(StartupSurface.Panel, new LightBoardSettings { StartupSurface = StartupSurface.Panel }.EffectiveStartupSurface);
    }

    [Fact]
    public void CreateAnnotationCanvasOptions_MapsDisableViewTransform( )
    {
        var defaults = new LightBoardSettings( );
        Assert.True(defaults.CreateAnnotationCanvasOptions(AnnotationBarMode.Screen).ViewTransformEnabled);
        Assert.True(defaults.CreateAnnotationCanvasOptions(AnnotationBarMode.SlideShow).ViewTransformEnabled);

        var screen = new LightBoardSettings { ScreenAnnotationDisableViewTransform = true };
        Assert.False(screen.CreateAnnotationCanvasOptions(AnnotationBarMode.Screen).ViewTransformEnabled);
        Assert.True(screen.CreateAnnotationCanvasOptions(AnnotationBarMode.SlideShow).ViewTransformEnabled);

        var slide = new LightBoardSettings { SlideShowAnnotationDisableViewTransform = true };
        Assert.True(slide.CreateAnnotationCanvasOptions(AnnotationBarMode.Screen).ViewTransformEnabled);
        Assert.False(slide.CreateAnnotationCanvasOptions(AnnotationBarMode.SlideShow).ViewTransformEnabled);
    }

    [Fact]
    public void EffectiveRawInputEnabled_DefaultOrExplicit_ReturnsExpected( )
    {
        Assert.True(new LightBoardSettings( ).EffectiveRawInputEnabled);
        Assert.True(new LightBoardSettings { RawInputEnabled = true }.EffectiveRawInputEnabled);
        Assert.False(new LightBoardSettings { RawInputEnabled = false }.EffectiveRawInputEnabled);
    }
}
