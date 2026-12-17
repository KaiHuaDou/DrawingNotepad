using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace InkCanvasNext;

public partial class InkCanvasNext
{
    private void Transition(InputSession? from, (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? to)
    {
        if (to is null)
        {
            if (from is null)
            {
                return;
            }

            ExitSlots(from, null, multiEntry: false);
            ReleaseState(from);
            Session = null;
            return;
        }

        var target = to.Value;
        Debug.Assert(ClaimOf(target.Kind) != ResourceClaim.None);

        var multiEntry = IsPrimaryMultiEntry(from, target);
        if (from is not null)
        {
            ExitSlots(from, target, multiEntry);
        }

        var sameBehavior = from is not null && from.Kind == target.Kind;
        var primary = target.Kind == BehaviorKind.Primary
            ? (sameBehavior ? from!.Primary : null) ?? new PrimaryState( )
            : null;
        var erase = target.Kind == BehaviorKind.Erase
            ? (sameBehavior ? from!.Erase : null) ?? new EraseState( )
            : null;

        if (target.Kind == BehaviorKind.Primary && target.Phase == SessionPhase.Pending && !sameBehavior)
        {
            SeedNativePointers(primary!);
        }

        EnterSlots(from, target, multiEntry, primary, erase);

        if (from is not null && !sameBehavior)
        {
            ReleaseState(from);
        }

        erase?.Source = target.Source;

        if (from is null)
        {
            var created = new InputSession
            {
                Kind = target.Kind,
                Phase = target.Phase,
                Primary = primary,
                Erase = erase
            };
            created.Pointers.AddRange(touches.Keys);

            Session = created;
        }
        else
        {
            from.Kind = target.Kind;
            from.Phase = target.Phase;
            from.Primary = primary;
            from.Erase = erase;
            SyncPointers(from);
        }
    }

    private static void ReleaseState(InputSession state)
    {
        if (state.Kind == BehaviorKind.Primary)
        {
            state.Primary = null;
        }
        else if (state.Kind == BehaviorKind.Erase)
        {
            state.Erase = null;
        }
    }

    private void SyncPointers(InputSession state)
    {
        state.Pointers.Clear( );
        state.Pointers.AddRange(touches.Keys);
    }

    private bool IsPrimaryMultiEntry(InputSession? from, (BehaviorKind Kind, SessionPhase Phase, EraseSource Source) to)
    {
        if (to.Kind != BehaviorKind.Primary || to.Phase != SessionPhase.Active)
        {
            return false;
        }

        if (from is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Active })
        {
            return false;
        }

        if (from is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Pending })
        {
            return CountTouches(touches).Fingers > 1;
        }

        return true;
    }

    private void ExitSlots(
        InputSession from,
        (BehaviorKind Kind, SessionPhase Phase, EraseSource Source)? to,
        bool multiEntry)
    {
        if (from.Kind == BehaviorKind.Primary && from.Primary is { CustomPipeline: true } primary)
        {
            EndMultiTouch(primary);
        }

        if (from.Kind == BehaviorKind.SelectionTransform)
        {
            // 套索被手势接管时放弃路径，保留进入前的选区
            if (to is not null && IsPathGesture)
            {
                ResetSelectionGesture( );
                selectionVisual.ClearLasso( );
            }

            EndSelectionTouch( );
        }

        // 擦除周期先于编辑模式恢复结算：周期结束的回调可能换工具，恢复须按新工具执行
        var fromCycle = UsesEraserCycle(from);
        var toCycle = to is not null && UsesEraserCycle(to.Value.Kind, to.Value.Source);
        if (fromCycle && !toCycle)
        {
            EndEraserCycle( );
        }

        if (from is { Kind: BehaviorKind.Erase, Phase: SessionPhase.Active } && SourceOf(from) == EraseSource.Palm)
        {
            ResetPalmEraseLifetime( );
        }

        if (to is null)
        {
            ReleaseAll( );
            ApplyModeToEditing(DrawingAttributes.Mode);

            // 手势期间不补余量也不刷新提示，结束时统一结算平移、补一屏余量并刷新一次
            ApplyView(CurrentView.Shifted(ApplyPendingRebase( )));
            UpdateEdgeHints( );
        }
        else if (OverridesEditing(from) && !TargetOverridesEditing(to.Value.Kind, to.Value.Phase, to.Value.Source, multiEntry))
        {
            ApplyModeToEditing(DrawingAttributes.Mode);
        }

        if (from.Kind == BehaviorKind.Primary && from.Primary is { } leaving && (to is null || to.Value.Kind != BehaviorKind.Primary))
        {
            if (leaving.Shape is not null)
            {
                CancelShape( );
            }

            if (from.Phase == SessionPhase.Pending && to is not null)
            {
                Laser.CancelActive( );
            }
            else
            {
                Laser.EndActive( );
            }

            leaving.StampArmed = false;
        }
    }

    private void EnterSlots(
        InputSession? from,
        (BehaviorKind Kind, SessionPhase Phase, EraseSource Source) to,
        bool multiEntry,
        PrimaryState? primary,
        EraseState? erase)
    {
        if (from is null && to.Kind == BehaviorKind.Primary && to.Phase == SessionPhase.Pending && Snapshot.IsStamp)
        {
            primary!.StampArmed = true;
        }

        if (to.Phase == SessionPhase.Pending
            && to.Kind is BehaviorKind.Primary or BehaviorKind.Erase
            && Snapshot.WantsPreemptiveCapture)
        {
            CaptureAll( );
        }

        var activation = (from is { Kind: BehaviorKind.Primary, Phase: SessionPhase.Pending }
                && to.Kind == BehaviorKind.Primary && to.Phase == SessionPhase.Active)
            || (from is { Kind: BehaviorKind.Erase, Phase: SessionPhase.Pending }
                && to.Kind == BehaviorKind.Erase && to.Phase == SessionPhase.Active && to.Source == EraseSource.Tool);
        if (activation && Snapshot.WantsPreemptiveCapture)
        {
            CaptureAll( );
        }

        switch (to.Kind)
        {
            case BehaviorKind.SelectionTransform:
                InnerCanvas.ClearWet( );
                CaptureAll( );
                BeginSelectionTouch( );
                break;
            case BehaviorKind.ViewTransform:
                if (from is not { Kind: BehaviorKind.ViewTransform })
                {
                    ReleaseAll( );
                    InnerCanvas.EditingMode = InkCanvasEditingMode.None;
                    InnerCanvas.ClearWet( );
                    CaptureAll( );

                    // 新平移累计位移清零，基线重立与手势中换指不清空
                    PanDisplacement = default;

                    // 手势开始补一屏余量，左/上已有空闲期补足的余量，这里只补右/下
                    ApplyView(CurrentView, prefetchLeftTop: false);
                }

                InitGesture( );
                break;
            case BehaviorKind.Erase when to.Phase == SessionPhase.Active && to.Source == EraseSource.Palm:
                HandOffDrawingStroke(from);
                BeginPalmEraseLifetime(erase!);
                ReleaseAll( );
                InnerCanvas.EditingMode = InkCanvasEditingMode.None;
                InnerCanvas.ClearWet( );
                CaptureAll( );
                break;
            case BehaviorKind.Primary when to.Phase == SessionPhase.Active && multiEntry:
                // 原绘制指在多指笔画里从触点续接，收笔处不渐细
                HandOffDrawingStroke(from, continues: true);
                ReleaseAll( );
                InnerCanvas.EditingMode = InkCanvasEditingMode.None;
                InnerCanvas.ClearWet( );
                CaptureAll( );
                StartPrimaryOutputs(primary!);
                primary!.CustomPipeline = true;

                if (Snapshot.IsStamp)
                {
                    primary.StampArmed = false;
                }

                break;
        }
    }

    private void SeedNativePointers(PrimaryState primary)
    {
        if (Snapshot.IsReadOnly || Snapshot.IsErase || Snapshot.IsCustomTool)
        {
            return;
        }

        foreach (var (id, contact) in touches)
        {
            if (!contact.IsPalm)
            {
                primary.Pointers[id] = new PrimaryPointer { Native = true };
            }
        }
    }

    private void JoinPrimaryPointer(PrimaryState primary, int touchId, Point canvasPoint)
    {
        if (Snapshot.IsShape || Snapshot.IsStamp)
        {
            if (Snapshot.IsStamp)
            {
                primary.StampArmed = false;
            }

            return;
        }

        if (Snapshot.IsLaser)
        {
            if (!Laser.HasCurrent(touchId))
            {
                Laser.Start(touchId, InnerCanvas.DefaultDrawingAttributes, canvasPoint);
            }

            primary.CustomPipeline = true;
            return;
        }

        if (!Snapshot.AllowsMultiDraw)
        {
            return;
        }

        if (!primary.CustomPipeline)
        {
            HandOffDrawingStroke(Session, continues: true);
            ReleaseAll( );
            InnerCanvas.EditingMode = InkCanvasEditingMode.None;
            InnerCanvas.ClearWet( );
            CaptureAll( );
            StartPrimaryOutputs(primary);
            primary.CustomPipeline = true;
        }
        else if (!primary.Pointers.TryGetValue(touchId, out var output) || output.Stroke is null)
        {
            StartPrimaryStroke(primary, touchId, canvasPoint);
        }
    }
}
