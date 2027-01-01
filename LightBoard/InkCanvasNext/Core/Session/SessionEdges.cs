using System;

namespace InkCanvasNext;

internal enum EdgeId : byte
{
    CreatePrimary,
    CreateLineErasePending,
    CreateAreaErasePending,
    CreateAreaEraseActive,
    CreatePalmErase,
    CreateView,
    CreateSelection,
    PrimaryDrag,
    PrimaryMultiDraw,
    PrimaryEnterView,
    PrimaryPendingToPalm,
    PrimaryToPalm,
    LineEraseDrag,
    LineEraseEnterView,
    LineErasePendingToPalm,
    LineEraseToPalm,
    AreaEraseDrag,
    AreaEraseEnterView,
    AreaErasePendingToPalm,
    AreaEraseToPalm,
    ViewToPalm,
    SelectionToPalm,
    SelectionToView,
    SelectionToMultiDraw,
    UpgradeToPalm,
    SplitEraserGroup,
    ExclusiveExit,
    ContactExit,
    ResetExit,
    ToolChanged
}

internal enum EdgeEvent : byte
{
    Down,
    Tick,
    PalmTakeover,
    Landing,
    Split,
    Exit,
    Reset
}

internal readonly record struct EdgeDef(EdgeId Id, SessionState From, SessionState To, EdgeEvent Event);

internal static class EdgeTable
{
    internal static readonly EdgeDef[] All =
    [
        new(EdgeId.CreatePrimary, SessionState.None, SessionState.PrimaryPending, EdgeEvent.Down),
        new(EdgeId.CreateLineErasePending, SessionState.None, SessionState.LineErasePending, EdgeEvent.Down),
        new(EdgeId.CreateAreaErasePending, SessionState.None, SessionState.AreaErasePending, EdgeEvent.Down),
        new(EdgeId.CreateAreaEraseActive, SessionState.None, SessionState.AreaEraseActive, EdgeEvent.Down),
        new(EdgeId.CreatePalmErase, SessionState.None, SessionState.ErasePalmActive, EdgeEvent.Down),
        new(EdgeId.CreateView, SessionState.None, SessionState.View, EdgeEvent.Down),
        new(EdgeId.CreateSelection, SessionState.None, SessionState.Selection, EdgeEvent.Down),
        new(EdgeId.PrimaryDrag, SessionState.PrimaryPending, SessionState.PrimaryActive, EdgeEvent.Tick),
        new(EdgeId.PrimaryMultiDraw, SessionState.PrimaryPending, SessionState.PrimaryActive, EdgeEvent.Tick),
        new(EdgeId.PrimaryEnterView, SessionState.PrimaryPending, SessionState.View, EdgeEvent.Tick),
        new(EdgeId.PrimaryPendingToPalm, SessionState.PrimaryPending, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.PrimaryToPalm, SessionState.PrimaryActive, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.LineEraseDrag, SessionState.LineErasePending, SessionState.LineEraseActive, EdgeEvent.Tick),
        new(EdgeId.LineEraseEnterView, SessionState.LineErasePending, SessionState.View, EdgeEvent.Tick),
        new(EdgeId.LineErasePendingToPalm, SessionState.LineErasePending, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.LineEraseToPalm, SessionState.LineEraseActive, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.AreaEraseDrag, SessionState.AreaErasePending, SessionState.AreaEraseActive, EdgeEvent.Tick),
        new(EdgeId.AreaEraseEnterView, SessionState.AreaErasePending, SessionState.View, EdgeEvent.Tick),
        new(EdgeId.AreaErasePendingToPalm, SessionState.AreaErasePending, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.AreaEraseToPalm, SessionState.AreaEraseActive, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.ViewToPalm, SessionState.View, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.SelectionToPalm, SessionState.Selection, SessionState.ErasePalmActive, EdgeEvent.PalmTakeover),
        new(EdgeId.SelectionToView, SessionState.Selection, SessionState.View, EdgeEvent.Tick),
        new(EdgeId.SelectionToMultiDraw, SessionState.Selection, SessionState.PrimaryActive, EdgeEvent.Tick),
        new(EdgeId.UpgradeToPalm, SessionState.AreaEraseActive, SessionState.ErasePalmActive, EdgeEvent.Landing),
        new(EdgeId.SplitEraserGroup, SessionState.None, SessionState.AreaEraseActive, EdgeEvent.Split),
        new(EdgeId.SplitEraserGroup, SessionState.None, SessionState.ErasePalmActive, EdgeEvent.Split),
        new(EdgeId.ExclusiveExit, SessionState.PrimaryPending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.PrimaryActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.LineErasePending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.LineEraseActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.AreaErasePending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.AreaEraseActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.ErasePalmActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.View, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ExclusiveExit, SessionState.Selection, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.PrimaryPending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.PrimaryActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.LineErasePending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.LineEraseActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.AreaErasePending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.AreaEraseActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.ErasePalmActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.View, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ContactExit, SessionState.Selection, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ResetExit, SessionState.PrimaryPending, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.PrimaryActive, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.LineErasePending, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.LineEraseActive, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.AreaErasePending, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.AreaEraseActive, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.ErasePalmActive, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.View, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ResetExit, SessionState.Selection, SessionState.None, EdgeEvent.Reset),
        new(EdgeId.ToolChanged, SessionState.LineErasePending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ToolChanged, SessionState.LineEraseActive, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ToolChanged, SessionState.AreaErasePending, SessionState.None, EdgeEvent.Exit),
        new(EdgeId.ToolChanged, SessionState.AreaEraseActive, SessionState.None, EdgeEvent.Exit),
    ];

    internal static EdgeDef Find(EdgeId id, SessionState from, SessionState? to = null)
    {
        foreach (var def in All)
        {
            if (def.Id == id && def.From == from && (to is null || def.To == to.Value))
            {
                return def;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(id), $"{id} has no row from {from}");
    }
}
