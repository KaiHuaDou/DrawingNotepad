using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

// 单指笔画擦：按会话管理轨迹命中输出与取消恢复
public partial class InkCanvasNext
{
    private bool UsesStrokeErase(InputSession session)
    {
        return Snapshot.IsEraseStroke
            && session.Position.IsToolErase
            && session.Contacts.CountTouches( ) == (Fingers: 1, Palms: 0);
    }

    private bool HandlesEvent(InputSession? session)
    {
        return session is not null
            && (Snapshot.HandlesEvent(session) || UsesStrokeErase(session));
    }

    private void UpdateStrokeEraser(InputSession session, TouchEventArgs? e)
    {
        if (e is not null && !session.Contacts.ContainsKey(e.TouchDevice.Id))
        {
            return;
        }

        if (session.StrokeEraser is null)
        {
            session.StrokeEraser = new StrokeEraser(this, session);
            session.StrokeEraser.Begin( );
            if (e is not null)
            {
                session.StrokeEraser.Append(e);
                return;
            }

            foreach (var contact in session.Contacts.Values)
            {
                session.StrokeEraser.Append(contact.CanvasPoint(InkHost));
                break;
            }

            return;
        }

        if (e is not null)
        {
            session.StrokeEraser.Append(e);
        }
    }

    private void ReleaseStrokeEraser(InputSession session)
    {
        if (session.StrokeEraser is not { } eraser)
        {
            return;
        }

        eraser.Cancel( );
        session.StrokeEraser = null;
        RenderLineEraserCursors( );
    }

    private void CancelStrokeErasers( )
    {
        foreach (var session in sessions.Snapshot( ))
        {
            ReleaseStrokeEraser(session);
        }
    }

    private void CommitStrokeEraser(InputSession session, TouchEventArgs e)
    {
        if (session.StrokeEraser is not { } eraser)
        {
            return;
        }

        eraser.Append(e);
        BeginEraseRecording(session);
        var removed = 0;
        try
        {
            var strokes = CommitLineEraseMarks(session);
            session.StrokeEraser = null;
            RenderLineEraserCursors( );
            if (strokes.Count > 0)
            {
                removed = RemoveStrokes(strokes);
            }

            RefreshLineEraseMarks( );
        }
        finally
        {
            EndEraseRecording( );
        }

        SealEraseBatch(session);
        if (removed > 0)
        {
            RaiseOperationCompleted(InkCanvasOperation.Erase);
        }
    }
}
