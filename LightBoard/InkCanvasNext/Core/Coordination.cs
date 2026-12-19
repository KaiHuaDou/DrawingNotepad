using System.Windows;

namespace InkCanvasNext;

/// <summary>
/// 画布指针协作态：独立态每指针一个任务，协作态所有纳入指针共享一个手势
/// </summary>
internal enum CoordinationMode : byte
{
    Independent,
    Collaborative
}

public partial class InkCanvasNext
{
    internal CoordinationMode Coordination { get; private set; } = CoordinationMode.Independent;

    /// <summary>
    /// 协作态唯一共享的触点组；独立态为空
    /// </summary>
    internal InputSession? CoordinationGroup { get; private set; }

    /// <summary>
    /// 橡皮工具已从 Pending 落入 Active，直到全部触点抬起才退出
    /// </summary>
    internal bool EraserCommitted { get; private set; }

    /// <summary>
    /// 新触点与当前协作集合的任一触点距离不超过间距阈值即纳入
    /// </summary>
    private bool IsWithinCluster(InputSession session, TouchContact contact)
    {
        foreach (var existing in session.Contacts.Values)
        {
            if (Geometry.Distance2(existing.Position, contact.Position) <= options.TouchSpacingThreshold2)
            {
                return true;
            }
        }

        return false;
    }

    private void EnterCollaboration(InputSession session)
    {
        Coordination = CoordinationMode.Collaborative;
        CoordinationGroup = session;
    }

    private void EnterEraserCommit( )
    {
        EraserCommitted = true;
    }

    private void ReleaseCoordinationGroup(InputSession session)
    {
        if (ReferenceEquals(CoordinationGroup, session))
        {
            CoordinationGroup = null;
        }
    }

    private void ResetCoordination( )
    {
        Coordination = CoordinationMode.Independent;
        CoordinationGroup = null;
        EraserCommitted = false;
    }
}
