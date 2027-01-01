using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;

namespace InkCanvasNext;

// 同时落指批次分配：够数的手指按距离划分擦除组，全部散开时整批转视口平移
public partial class InkCanvasNext
{
    private void FormPalmEraseGroups( )
    {
        var fingerTarget = options.PalmEraseFingers;
        if (options.SimultaneousTouchWindow <= 0 || fingerTarget <= 0)
        {
            return;
        }

        var batch = CollectLandingBatch( );
        if (batch.Count < fingerTarget || BatchOwnedBySelection(batch))
        {
            return;
        }

        var groups = touches.BuildContactGroups(batch, options.TouchSpacingThreshold2);

        // 全部分散：整批转视口平移，批次已入擦除会话时并入一个掌擦会话
        if (groups.Count == batch.Count)
        {
            AllocateBatchView(batch);
            return;
        }

        if (IsReadOnly)
        {
            return;
        }

        // 成组手指划为掌擦；落单手指（含批次前已按下的手指）保持现状。
        // 擦除类会话中的手指组整组合并；绘制与视口会话中的组按橡皮圆拆分
        foreach (var group in groups)
        {
            if (group.Count < 2)
            {
                continue;
            }

            if (MergeGroupWhole(group))
            {
                EnsurePalmGroup(group);
            }
            else
            {
                foreach (var circleGroup in SplitCircleGroups(touches, group))
                {
                    EnsurePalmGroup(circleGroup);
                }
            }
        }
    }

    private bool MergeGroupWhole(List<int> ids)
    {
        foreach (var id in ids)
        {
            if (sessions.Owner(id) is { } owner
                && owner.Kind is BehaviorKind.Primary or BehaviorKind.ViewTransform)
            {
                return false;
            }
        }

        return true;
    }

    private bool BatchOwnedBySelection(List<int> batch)
    {
        foreach (var id in batch)
        {
            if (sessions.Owner(id) is { } owner && owner.Kind == BehaviorKind.SelectionTransform)
            {
                return true;
            }
        }

        return false;
    }

    // 按橡皮圆把触点划分为擦除组：圆边缘外超过并入距离即另起一组
    private List<List<int>> SplitCircleGroups(OrderedDictionary<int, TouchContact> contacts, List<int> ids)
    {
        var groups = new List<(List<int> Ids, OrderedDictionary<int, TouchContact> Members)>( );
        foreach (var id in ids)
        {
            var contact = contacts[id];
            var candidate = ResolveCandidateCircle(contact);
            var threshold = Math.Max(options.EraserJoinDistance, candidate.Radius);
            var best = -1;
            var bestDistance = double.MaxValue;
            for (var i = 0; i < groups.Count; i++)
            {
                var circle = ResolveEraserCircle(groups[i].Members, null);
                if (!circle.Within(contact.Position, threshold))
                {
                    continue;
                }

                var distance = circle.DistanceTo(contact.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = i;
                }
            }

            if (best < 0)
            {
                var members = new OrderedDictionary<int, TouchContact>
                {
                    [id] = contact
                };
                groups.Add(([id], members));
            }
            else
            {
                groups[best].Ids.Add(id);
                groups[best].Members[id] = contact;
            }
        }

        var result = new List<List<int>>(groups.Count);
        foreach (var (Ids, Members) in groups)
        {
            result.Add(Ids);
        }

        return result;
    }

    /// <summary>
    /// 近乎同时落下的手指：按下时刻跨度在窗口内且位移未超容差
    /// </summary>
    private List<int> CollectLandingBatch( )
    {
        var tolerance2 = options.SimultaneousTouchMoveTolerance2;
        var maxTick = long.MinValue;
        foreach (var (_, contact) in touches)
        {
            if (!contact.IsPalm && contact.MaxMove2 <= tolerance2 && contact.DownTick > maxTick)
            {
                maxTick = contact.DownTick;
            }
        }

        var batch = new List<int>( );
        if (maxTick == long.MinValue)
        {
            return batch;
        }

        foreach (var (id, contact) in touches)
        {
            if (contact.IsPalm || contact.MaxMove2 > tolerance2)
            {
                continue;
            }

            if (Stopwatch.GetElapsedTime(contact.DownTick, maxTick).TotalMilliseconds <= options.SimultaneousTouchWindow)
            {
                batch.Add(id);
            }
        }

        return batch;
    }

    /// <summary>
    /// 整批散开：并入一个视口会话；批次已进入擦除会话时并入一个掌擦会话
    /// </summary>
    private void AllocateBatchView(List<int> batch)
    {
        foreach (var id in batch)
        {
            if (sessions.Owner(id) is { } owner && owner.Kind == BehaviorKind.Erase)
            {
                if (!IsReadOnly)
                {
                    EnsurePalmGroup(batch);
                }

                return;
            }
        }

        if (!options.ViewTransformEnabled)
        {
            return;
        }

        foreach (var id in batch)
        {
            if (sessions.Owner(id) is { } owner && owner.Primary is { CustomPipeline: true })
            {
                owner.CancelPrimaryOutput(id);
            }
        }

        var session = new InputSession { ReadOnly = IsReadOnly };
        foreach (var id in batch)
        {
            session.AddPointer(id, touches[id]);
        }

        CreateSession(session, EdgeId.CreateView, Snapshot);
        EnterCollaboration(session);
        EndOtherSessions(session);
    }

    /// <summary>
    /// 一组手指保证恰好有一个掌擦会话；已有掌擦时把组内其余手指并入
    /// </summary>
    private void EnsurePalmGroup(List<int> ids)
    {
        var target = FindPalmSession(ids);
        if (target is null)
        {
            var tool = sessions.Owner(ids[0])?.Tool ?? Snapshot;
            var session = new InputSession( );
            foreach (var id in ids)
            {
                if (sessions.Owner(id) is { } owner)
                {
                    owner.CancelPrimaryOutput(id);
                    sessions.DetachPointer(owner, id);
                    if (owner.Contacts.Count == 0)
                    {
                        // 先结束橡皮周期再退出：否则每个被并的擦除会话各自补发一次 Erase 操作
                        ReleaseSessionEraser(owner);
                        ApplyEdge(owner, EdgeId.ContactExit);
                    }
                }

                session.AddPointer(id, touches[id]);
            }

            CreateSession(session, EdgeId.SplitEraserGroup, tool, SessionState.ErasePalmActive, allowOverlap: true);
            return;
        }

        foreach (var id in ids)
        {
            if (sessions.Owner(id) is { } owner)
            {
                if (owner.Position.IsPalmErase)
                {
                    continue;
                }

                owner.CancelPrimaryOutput(id);
                sessions.DetachPointer(owner, id);
                if (owner.Contacts.Count == 0)
                {
                    ReleaseSessionEraser(owner);
                    ApplyEdge(owner, EdgeId.ContactExit);
                }

                sessions.AttachPointer(target, id, touches[id]);
            }
            else
            {
                sessions.AttachPointer(target, id, touches[id]);
            }
        }

        target.CaptureAll(InkHost);
    }

    private InputSession? FindPalmSession(List<int> ids)
    {
        foreach (var id in ids)
        {
            if (sessions.Owner(id) is { } owner && owner.Position.IsPalmErase)
            {
                return owner;
            }
        }

        return null;
    }

    // 进入擦除会话时的橡皮圆分组：按落下顺序逐个并入已有组或新建组
    private void GroupSessionErasers(InputSession session)
    {
        if (session.Position.Kind != BehaviorKind.Erase
            || session.Position.Phase != SessionPhase.Active
            || session.Contacts.Count <= 1)
        {
            return;
        }

        var ids = new List<int>(session.Contacts.Keys);

        var groups = SplitCircleGroups(session.Contacts, ids);
        if (groups.Count <= 1)
        {
            return;
        }

        var splitTo = session.Position.IsPalmErase ? SessionState.ErasePalmActive : SessionState.AreaEraseActive;
        for (var i = 1; i < groups.Count; i++)
        {
            var newSession = new InputSession( );
            foreach (var id in groups[i])
            {
                var contact = session.Contacts[id];
                sessions.DetachPointer(session, id);
                newSession.AddPointer(id, contact);
            }

            if (newSession.Contacts.Count > 0)
            {
                CreateSession(newSession, EdgeId.SplitEraserGroup, session.Tool, splitTo);
            }
        }
    }
}
