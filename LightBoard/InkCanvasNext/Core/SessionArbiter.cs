using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    internal InputSession? Session { get; set; }

    internal bool HasSession => Session is not null;

    /// <summary>
    /// 内容平移会改动手势基线，只在没有会话时执行
    /// </summary>
    internal bool CanRebase => Session is null;

    /// <summary>
    /// 是否有输入序列在途：存在会话，或原生墨迹画布持有笔捕获
    /// </summary>
    public bool IsGestureActive => Session is not null || InnerCanvas.IsStylusCaptured;

    internal bool IsSelectionSession => Session is { Kind: BehaviorKind.SelectionTransform };

    internal bool IsPalmEraseSession => Session is { Kind: BehaviorKind.Erase, Erase.Source: EraseSource.Palm };

    /// <summary>
    /// 当前工具快照，工具差异判定的唯一读取入口
    /// </summary>
    internal ToolSnapshot Snapshot => new(DrawingAttributes.Mode, DrawingAttributes.ShapeKind, DrawingAttributes.Stamp, IsReadOnly);

    /// <summary>
    /// 会话迁移入口：手掌接管先于各行为规则，规则表见 SessionArbiter.Rules
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void UpdateSession( )
    {
        var (count, palmCount) = CountTouches(touches);

        if (IsPalmTakeover(Session, count, palmCount))
        {
            ApplyTarget((BehaviorKind.Erase, SessionPhase.Active, EraseSource.Palm));
            return;
        }

        var d2 = GetMaxDistance2(touches, count);
        var l2 = options.TouchSpacingThreshold2;
        var c2 = options.TouchDisplacementThreshold2;
        var x2 = Get1stFingerDispl2(touches, touchStarts);
        var tool = Snapshot;
        var multiDrawFromDrawOnly = options.MultiDrawFromDrawOnly;
        var canEnterMultiDraw = tool.AllowsMultiDraw
            && (!multiDrawFromDrawOnly || Session is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active });
        var palm = tool.EraseByPalm && count >= options.PalmEraseFingers;
        var (selectionAllInside, selectionMixed) = tool.IsSelectionEntry && count >= 2
            ? ClassifyTouchesAgainstSelection( )
            : (false, false);
        var selectionAllOutside = !selectionAllInside && !selectionMixed;

        var target = Session switch
        {
            null => ReconcileEmpty(
                count,
                d2,
                l2,
                palm,
                canEnterMultiDraw,
                tool,
                selectionMixed,
                selectionAllInside),

            { Kind: BehaviorKind.Primary } current => ReconcilePrimary(
                current,
                count,
                d2,
                l2,
                c2,
                x2,
                palm,
                canEnterMultiDraw,
                multiDrawFromDrawOnly,
                tool),

            { Kind: BehaviorKind.Erase } current => ReconcileErase(
                current,
                count,
                touches.Count,
                d2,
                l2,
                c2,
                x2,
                palm,
                canEnterMultiDraw,
                multiDrawFromDrawOnly,
                tool),

            { Kind: BehaviorKind.ViewTransform } current => ReconcileView(current, count),

            { Kind: BehaviorKind.SelectionTransform } => ReconcileSelection(
                count,
                d2,
                l2,
                selectionMixed,
                selectionAllOutside,
                palm,
                canEnterMultiDraw,
                IsPathGesture),

            _ => null,
        };

        ApplyTarget(target);
    }

    private void ApplyTarget((BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? target)
    {
        if (target is null)
        {
            if (Session is not null)
            {
                Transition(Session, null);
            }

            return;
        }

        if (Session is not null && SamePosition(Session, target.Value))
        {
            return;
        }

        Transition(Session, target);
    }

    private static bool SamePosition(InputSession state, (BehaviorKind Kind, SessionPhase Phase, EraseSource Source) target)
    {
        if (state.Kind != target.Kind || state.Phase != target.Phase)
        {
            return false;
        }

        return target.Kind != BehaviorKind.Erase || SourceOf(state) == target.Source;
    }

    private static EraseSource SourceOf(InputSession state)
    {
        return state.Kind == BehaviorKind.Erase
            ? state.Erase?.Source ?? EraseSource.Tool
            : EraseSource.Tool;
    }

    private static ResourceClaim ClaimOf(BehaviorKind kind)
    {
        return kind switch
        {
            BehaviorKind.Primary or BehaviorKind.Erase => ResourceClaim.InkWrite,
            BehaviorKind.ViewTransform => ResourceClaim.View,
            BehaviorKind.SelectionTransform => ResourceClaim.Selection,
            _ => ResourceClaim.None,
        };
    }

    /// <summary>
    /// 把当前行为的在途输出提交为完整单元
    /// </summary>
    private void FlushCurrent( )
    {
        if (Session is not { } current)
        {
            return;
        }

        switch (current.Kind)
        {
            case BehaviorKind.Primary:
                FlushPrimary(current);
                break;
            case BehaviorKind.Erase:
                EndEraserCycle( );
                break;
            case BehaviorKind.SelectionTransform:
                EndSelectionTouch( );
                break;
        }
    }

    private void FlushPrimary(InputSession current)
    {
        InnerCanvas.CommitStroke( );
        if (current.Primary is { CustomPipeline: true } primary)
        {
            EndMultiTouch(primary);
        }
    }

    private void DispatchMove(TouchEventArgs e)
    {
        if (Session is not { } current)
        {
            return;
        }

        switch (current.Kind)
        {
            case BehaviorKind.Primary:
                UpdateShapeIfActive(e);
                UpdateLaserIfActive(e);
                if (current.Phase == SessionPhase.Pending)
                {
                    UpdateSession( );
                }
                else if (ContinueMultiTouchStroke(e.TouchDevice.Id, e.GetTouchPoint(InnerCanvas).Position))
                {
                    e.Handled = true;
                }

                break;

            case BehaviorKind.Erase:
                if (current.Phase == SessionPhase.Pending)
                {
                    UpdateSession( );
                }

                break;

            case BehaviorKind.ViewTransform:
                UpdateViewTransform( );
                break;

            case BehaviorKind.SelectionTransform:
                UpdateSelectionTouch( );
                break;
        }
    }

    private void OnExternalViewChanged(View previous, View current)
    {
        if (Session is { Kind: BehaviorKind.ViewTransform })
        {
            RebaseViewGesture( );
            return;
        }

        if (Session is { Kind: BehaviorKind.SelectionTransform })
        {
            RebaseSelectionGesture( );
        }
    }
}
