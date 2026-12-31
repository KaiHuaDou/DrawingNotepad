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

    private void EnterCollaboration(InputSession session)
    {
        Coordination = CoordinationMode.Collaborative;
        CoordinationGroup = session;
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
    }
}
