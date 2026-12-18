using System.Runtime.CompilerServices;

namespace InkCanvasNext;

internal readonly record struct ToolSnapshot(InkCanvasNextMode Mode, ShapeKind ShapeKind, StampAction Stamp, bool IsReadOnly)
{
    internal bool IsStamp => !IsReadOnly && Stamp != StampAction.None;

    internal bool IsSelectionEntry => !IsReadOnly && Mode == InkCanvasNextMode.Select && !IsStamp;

    internal bool IsSelect => !IsReadOnly && Mode == InkCanvasNextMode.Select;

    internal bool IsAreaErase => !IsReadOnly && Mode == InkCanvasNextMode.EraseArea;

    internal bool IsShape => !IsReadOnly && Mode == InkCanvasNextMode.Shape;

    internal bool IsErase => !IsReadOnly && Mode is InkCanvasNextMode.EraseArea or InkCanvasNextMode.EraseStroke;

    internal bool IsLaser => !IsReadOnly && Mode == InkCanvasNextMode.Laser;

    /// <summary>
    /// 手掌擦除是否可用；只读模式关闭
    /// </summary>
    internal bool EraseByPalm => !IsReadOnly;

    internal bool AllowsMultiDraw => !IsReadOnly && !IsErase;

    /// <summary>
    /// 自定义工具：鼠标经合成触点进入触摸状态机；原生工具（墨迹/按笔擦）维持原生鼠标路径
    /// </summary>
    internal bool IsCustomTool => IsStamp || IsShape || IsSelect || IsAreaErase || IsLaser;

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

public partial class InkCanvasNext
{
    /// <summary>
    /// 最早会话的特征；多会话下仅用于调试展示，不参与行为判定
    /// </summary>
    internal SessionTraits Traits => Session is { } session ? session.Traits : default;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool UsesEraserCycle(InputSession? state)
    {
        if (state is null)
        {
            return false;
        }

        if (state.Position.IsPalmErase)
        {
            return true;
        }

        return Snapshot.IsAreaErase && state.AreaEraseHost;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool UsesEraserCycle(SessionPosition position)
    {
        if (position.IsPalmErase)
        {
            return true;
        }

        return Snapshot.IsAreaErase && position.AreaEraseHost;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool HandlesEvent(InputSession? state)
    {
        return (state?.BlocksNativeInput ?? false)
            || UsesEraserCycle(state)
            || (Snapshot.IsStamp && state is { Kind: BehaviorKind.Primary });
    }
}
