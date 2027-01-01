using System;
using System.Windows;

namespace LightBoard;

// 白板关闭与整体退出
internal static partial class Workspace
{
    private static bool boardClosed;

    public static void Exit( )
    {
        if (exiting)
        {
            return;
        }

        if (board is not null)
        {
            boardClosed = false;
            exiting = true;
            board.Close( );
            exiting = false;
            if (!boardClosed)
            {
                return;
            }
        }

        exiting = true;
        PresentationAnnotation.SetEnabled(false);
        screenBar?.Close( );
        settingsWindow?.Close( );
        panel?.Close( );
        Application.Current.Shutdown( );
    }

    private static void OnBoardClosed(object? o, EventArgs e)
    {
        boardClosed = true;
        board = null;
        if (!exiting)
        {
            Exit( );
        }
    }

    private static void OnBoardStateChanged(object? o, EventArgs e)
    {
        if (exiting)
        {
            return;
        }

        SyncVisibility( );
        NotifyChanged( );
    }
}
