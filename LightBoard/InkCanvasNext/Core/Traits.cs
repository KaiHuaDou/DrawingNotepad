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
/// <param name="BlocksNativeInput">事件全程接管（Down/Move/Up 均 Handled），原生管线不接管收笔与选区移动</param>
/// <param name="OverridesEditing">持有画布级手势：进入时把原生编辑模式压为 None，退出时恢复</param>
/// <param name="PalmErase">掌擦会话：触点包络作为橡皮实时擦除</param>
/// <param name="AreaEraseHost">面积擦宿主：EraseArea 工具在这些上下文中持续擦除</param>
internal readonly record struct SessionTraits(
    bool BlocksNativeInput = false,
    bool OverridesEditing = false,
    bool PalmErase = false,
    bool AreaEraseHost = false
);

public partial class InkCanvasNext
{
    internal SessionTraits Traits => TraitsOf(Session);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SessionTraits TraitsOf(InputSession? state)
    {
        return new(
            BlocksNativeInput: BlocksNativeInput(state),
            OverridesEditing: OverridesEditing(state),
            PalmErase: state is { Kind: BehaviorKind.Erase, Erase.Source: EraseSource.Palm },
            AreaEraseHost: AreaEraseHost(state));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool BlocksNativeInput(InputSession? state)
    {
        return state is { Kind: BehaviorKind.ViewTransform }
            or { Kind: BehaviorKind.SelectionTransform }
            or { Kind: BehaviorKind.Primary, Primary.CustomPipeline: true };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool OverridesEditing(InputSession? state)
    {
        return state is { Kind: BehaviorKind.ViewTransform }
            or { Kind: BehaviorKind.Primary, Primary.CustomPipeline: true }
            or { Kind: BehaviorKind.Erase, Phase: SessionPhase.Active, Erase.Source: EraseSource.Palm };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool AreaEraseHost(InputSession? state)
    {
        return state is { Kind: BehaviorKind.Primary }
            or { Kind: BehaviorKind.Erase, Erase.Source: EraseSource.Tool };
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool UsesEraserCycle(InputSession? state)
    {
        if (state is null)
        {
            return false;
        }

        var source = state.Kind == BehaviorKind.Erase
            ? state.Erase?.Source ?? EraseSource.Tool
            : EraseSource.Tool;
        return UsesEraserCycle(state.Kind, source);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal bool UsesEraserCycle(BehaviorKind kind, EraseSource source)
    {
        var palmErase = kind == BehaviorKind.Erase && source == EraseSource.Palm;
        var areaHost = kind == BehaviorKind.Primary || (kind == BehaviorKind.Erase && source == EraseSource.Tool);
        return palmErase || (Snapshot.IsAreaErase && areaHost);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool TargetOverridesEditing(BehaviorKind kind, SessionPhase phase, EraseSource source, bool multiEntry)
    {
        return kind == BehaviorKind.ViewTransform
            || (kind == BehaviorKind.Primary && multiEntry)
            || (kind == BehaviorKind.Erase && phase == SessionPhase.Active && source == EraseSource.Palm);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool HandlesEvent(InputSession? state)
    {
        return BlocksNativeInput(state)
            || UsesEraserCycle(state)
            || (Snapshot.IsStamp && state is { Kind: BehaviorKind.Primary });
    }
}
