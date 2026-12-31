namespace InkCanvasNext;

internal readonly record struct ToolSnapshot(InkCanvasNextMode Mode, ShapeKind ShapeKind, StampAction Stamp)
{
    internal bool IsStamp => Stamp != StampAction.None;

    internal bool IsSelectionEntry => Mode == InkCanvasNextMode.Select && !IsStamp;

    internal bool IsAreaErase => Mode == InkCanvasNextMode.EraseArea;

    internal bool IsEraseStroke => Mode == InkCanvasNextMode.EraseStroke;

    internal bool IsShape => Mode == InkCanvasNextMode.Shape;

    internal bool IsErase => Mode is InkCanvasNextMode.EraseArea or InkCanvasNextMode.EraseStroke;

    internal bool IsLaser => Mode == InkCanvasNextMode.Laser;

    internal bool AllowsMultiDraw => !IsStamp && Mode is InkCanvasNextMode.Ink or InkCanvasNextMode.Select or InkCanvasNextMode.Laser;

    /// <summary>
    /// 墨迹绘制工具：主操作进入自绘笔画输出
    /// </summary>
    internal bool IsInk => Mode == InkCanvasNextMode.Ink;

    internal bool WantsPreemptiveCapture => IsAreaErase || IsStamp;
}

/// <summary>
/// 会话位置的元数据：每项回答一个独立问题，编辑模式覆盖与事件答复由本表推导
/// </summary>
internal readonly record struct SessionTraits(
    bool BlocksNativeInput = false,
    bool OverridesEditing = false,
    bool PalmErase = false,
    bool AreaEraseHost = false
);
