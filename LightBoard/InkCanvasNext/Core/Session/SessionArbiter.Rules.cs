namespace InkCanvasNext;

internal readonly record struct SessionEvent(
    int TotalCount,
    int FingerCount,
    int PalmCount,
    double D2,
    double L2,
    double C2,
    double X2,
    bool Simultaneous,
    bool Palm,
    bool CanEnterMultiDraw,
    bool MultiDrawFromDrawOnly,
    bool ViewTransformEnabled,
    bool ToolIsErase,
    bool ToolAllowsMultiDraw,
    bool ToolIsStamp,
    bool EraseByPalm,
    bool SelectionMixed,
    bool SelectionAllOutside,
    bool SelectionPalmOutside,
    bool IsPathGesture,
    bool ReadOnly,
    bool DownTogether,
    bool MovedBeyondTap);

internal static class SessionRules
{
    internal static EdgeId? ResolveTick(SessionState state, in SessionEvent e)
    {
        if (e.TotalCount == 0)
        {
            return EdgeId.ContactExit;
        }

        if (e.ReadOnly)
        {
            return state == SessionState.PrimaryPending
                && e.ViewTransformEnabled
                && e.FingerCount >= 2
                && e.D2 <= e.L2
                && e.Simultaneous
                ? EdgeId.PrimaryEnterView
                : null;
        }

        if (ResolvePalm(state, e) is { } palm)
        {
            return palm;
        }

        return state switch
        {
            SessionState.PrimaryPending or SessionState.LineErasePending or SessionState.AreaErasePending
                => ResolvePending(state, e),
            SessionState.PrimaryActive or SessionState.LineEraseActive or SessionState.AreaEraseActive
                => e.FingerCount == 0 ? EdgeId.ContactExit : null,
            SessionState.Selection => e.FingerCount == 0 ? EdgeId.ContactExit : ResolveSelection(e),
            SessionState.View => ResolveView(e),
            _ => null,
        };
    }

    private static EdgeId? ResolvePalm(SessionState state, in SessionEvent e)
    {
        if (e.PalmCount == 0 || !e.EraseByPalm || e.ReadOnly)
        {
            return null;
        }

        var takeover = state == SessionState.Selection
            ? e.SelectionPalmOutside
            : state switch
            {
                SessionState.PrimaryPending or SessionState.LineErasePending or SessionState.AreaErasePending => true,
                SessionState.View or SessionState.PrimaryActive or SessionState.LineEraseActive
                    or SessionState.AreaEraseActive => e.FingerCount == 0,
                _ => false,
            };
        if (!takeover)
        {
            return null;
        }

        return state switch
        {
            SessionState.PrimaryPending => EdgeId.PrimaryPendingToPalm,
            SessionState.PrimaryActive => EdgeId.PrimaryToPalm,
            SessionState.LineErasePending => EdgeId.LineErasePendingToPalm,
            SessionState.LineEraseActive => EdgeId.LineEraseToPalm,
            SessionState.AreaErasePending => EdgeId.AreaErasePendingToPalm,
            SessionState.AreaEraseActive => EdgeId.AreaEraseToPalm,
            SessionState.View => EdgeId.ViewToPalm,
            SessionState.Selection => EdgeId.SelectionToPalm,
            _ => null,
        };
    }

    private static EdgeId? ResolvePending(SessionState state, in SessionEvent e)
    {
        if (e.ToolIsStamp && e.FingerCount >= 2)
        {
            if (!e.MovedBeyondTap)
            {
                return null;
            }

            return e.ViewTransformEnabled && e.D2 <= e.L2 && e.DownTogether
                ? EdgeId.PrimaryEnterView
                : null;
        }

        if (e.FingerCount == 1 && e.X2 > e.C2)
        {
            return state switch
            {
                SessionState.PrimaryPending => EdgeId.PrimaryDrag,
                SessionState.LineErasePending => EdgeId.LineEraseDrag,
                _ => EdgeId.AreaEraseDrag,
            };
        }

        if (e.FingerCount >= 3 && e.Palm && e.Simultaneous && (e.D2 <= e.L2 || e.ToolIsErase))
        {
            return state switch
            {
                SessionState.PrimaryPending => EdgeId.PrimaryPendingToPalm,
                SessionState.LineErasePending => EdgeId.LineErasePendingToPalm,
                _ => EdgeId.AreaErasePendingToPalm,
            };
        }

        if (e.ViewTransformEnabled && e.FingerCount >= 2 && e.D2 <= e.L2 && e.Simultaneous)
        {
            return EnterViewEdge(state);
        }

        if (state is SessionState.LineErasePending or SessionState.AreaErasePending && e.X2 > e.C2)
        {
            return state == SessionState.LineErasePending ? EdgeId.LineEraseDrag : EdgeId.AreaEraseDrag;
        }

        if (e.FingerCount >= 2 && e.D2 > e.L2 && e.CanEnterMultiDraw && state == SessionState.PrimaryPending)
        {
            return EdgeId.PrimaryMultiDraw;
        }

        if (e.ViewTransformEnabled && e.FingerCount >= 2 && e.D2 > e.L2
            && e.MultiDrawFromDrawOnly && e.ToolAllowsMultiDraw && e.Simultaneous
            && state == SessionState.PrimaryPending)
        {
            return EdgeId.PrimaryEnterView;
        }

        return null;
    }

    private static EdgeId EnterViewEdge(SessionState state)
    {
        return state switch
        {
            SessionState.PrimaryPending => EdgeId.PrimaryEnterView,
            SessionState.LineErasePending => EdgeId.LineEraseEnterView,
            _ => EdgeId.AreaEraseEnterView,
        };
    }

    private static EdgeId? ResolveView(in SessionEvent e)
    {
        if (e.FingerCount == 0)
        {
            return EdgeId.ContactExit;
        }

        if (e.FingerCount >= 3 && e.Palm && e.Simultaneous && (e.D2 <= e.L2 || e.ToolIsErase))
        {
            return EdgeId.ViewToPalm;
        }

        return null;
    }

    private static EdgeId? ResolveSelection(in SessionEvent e)
    {
        if (e.FingerCount >= 3 && e.SelectionMixed)
        {
            return null;
        }

        if (e.FingerCount >= 3 && e.SelectionAllOutside && e.Palm && e.Simultaneous && e.D2 <= e.L2)
        {
            return EdgeId.SelectionToPalm;
        }

        if (e.FingerCount >= 3 && e.SelectionAllOutside && e.D2 <= e.L2 && e.Simultaneous)
        {
            return e.ViewTransformEnabled ? EdgeId.SelectionToView : null;
        }

        if (e.FingerCount == 2 && e.SelectionAllOutside && e.D2 <= e.L2 && e.IsPathGesture && e.Simultaneous)
        {
            return e.ViewTransformEnabled ? EdgeId.SelectionToView : null;
        }

        if (e.FingerCount >= 2 && e.SelectionAllOutside && e.D2 > e.L2 && e.CanEnterMultiDraw && e.Simultaneous)
        {
            return EdgeId.SelectionToMultiDraw;
        }

        return null;
    }
}
