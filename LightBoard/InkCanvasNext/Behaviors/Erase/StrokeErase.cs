using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace InkCanvasNext;

// 单指笔画擦：按会话管理轨迹命中输出与取消恢复
public partial class InkCanvasNext
{
    private bool UsesStrokeErase(InputSession session)
    {
        return !IsReadOnly
            && Snapshot.Mode == InkCanvasNextMode.EraseStroke
            && session.Position.IsToolErase
            && touches.Count == 1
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
            session.StrokeEraser = new StrokeEraser(this);
            session.StrokeEraser.Begin( );
            if (e is not null)
            {
                session.StrokeEraser.Append(e);
                return;
            }

            foreach (var contact in session.Contacts.Values)
            {
                session.StrokeEraser.Append(contact.CanvasPoint(InnerCanvas));
                break;
            }

            return;
        }

        if (e is not null)
        {
            session.StrokeEraser.Append(e);
        }
    }

    private void UpdateStrokeEraserCursor(InputSession session)
    {
        foreach (var contact in session.Contacts.Values)
        {
            ShowLineEraserCursor(contact.Position);
            return;
        }

        HideLineEraserCursor( );
    }

    private void ReleaseStrokeEraser(InputSession session)
    {
        HideLineEraserCursor( );

        if (session.StrokeEraser is not { } eraser)
        {
            return;
        }

        eraser.Cancel( );
        session.StrokeEraser = null;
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
        var strokes = eraser.RestoreMarked( );
        session.StrokeEraser = null;
        HideLineEraserCursor( );

        if (strokes.Count == 0)
        {
            return;
        }

        BeginEraseRecording(session);
        int removed;
        try
        {
            removed = RemoveStrokes(strokes);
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
