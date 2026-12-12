using System;

using InkCanvasNext;

namespace LightBoard;

// 工具自动回退：橡皮、荧光笔、选择完成设定的操作次数后回到画笔
internal sealed partial class ToolSession
{
    private (bool Highlighter, InkCanvasNextMode Mode, StampAction Stamp) identity;
    private int operationCount;
    private bool selectionUsed;

    /// <summary>
    /// 橡皮、荧光笔、选择用完是否自动回到画笔
    /// </summary>
    public bool AutoRevert { get; set; }

    /// <summary>
    /// 自动回退前的操作次数
    /// </summary>
    public int AutoRevertCount { get; set; }

    /// <summary>
    /// 是否在橡皮圈上显示剩余次数
    /// </summary>
    public bool ShowRevertCount { get; set; }

    /// <summary>
    /// 记一次工具操作；达到设定次数时回到画笔
    /// </summary>
    public void CountToolOperation( )
    {
        if (!AutoRevert)
        {
            return;
        }

        if (++operationCount < AutoRevertCount)
        {
            UpdateRevertLabel( );
            return;
        }

        Revert( );
    }

    private void Revert( )
    {
        canvas.DrawingAttributes = canvas.DrawingAttributes with
        {
            Mode = InkCanvasNextMode.Ink,
            Stamp = StampAction.None,
            DrawingAttributes = pen
        };
    }

    // 工具身份变化时清零：换工具、进出荧光笔、进出印章都从零开始计数
    private void TrackIdentity( )
    {
        var tool = canvas.DrawingAttributes;
        var current = (tool.DrawingAttributes.IsHighlighter, tool.Mode, tool.Stamp);

        if (current == identity)
        {
            return;
        }

        identity = current;
        operationCount = 0;
        selectionUsed = false;
    }

    // 选择按会话计数：选区建立不算，清空才算
    private void TrackSelection( )
    {
        var tool = canvas.DrawingAttributes;
        if (tool.Mode != InkCanvasNextMode.Select || tool.Stamp != StampAction.None)
        {
            selectionUsed = false;
            return;
        }

        if (canvas.HasSelection)
        {
            selectionUsed = true;
            return;
        }

        if (!selectionUsed)
        {
            return;
        }

        selectionUsed = false;
        CountToolOperation( );
    }

    private void CanvasDrawingAttributesChanged(object? o, EventArgs e)
    {
        if (canvas.DrawingAttributes.Mode != InkCanvasNextMode.Shape)
        {
            shapeKeep = false;
            ShapeDoubleClick = false;
        }

        TrackIdentity( );
        UpdateRevertLabel( );
        OnChanged( );
    }

    private void CanvasSelectionChanged(object? o, EventArgs e)
    {
        TrackSelection( );
        OnChanged( );
    }

    private void CanvasOperationCompleted(object? o, InkCanvasOperationEventArgs e)
    {
        var tool = e.DrawingAttributes;

        if (e.Operation == InkCanvasOperation.Stroke)
        {
            if (tool.Mode == InkCanvasNextMode.Shape)
            {
                // 形状成功提交一笔即回画笔；双击固定的本次激活保持
                if (!shapeKeep)
                {
                    Revert( );
                }

                return;
            }

            if (tool.DrawingAttributes.IsHighlighter)
            {
                CountToolOperation( );
            }

            return;
        }

        if (IsToolMode(tool.Mode))
        {
            CountToolOperation( );
        }
    }

    // 剩余次数只在橡皮激活、启用自动回退与显示时出现，到 0 即回退并清空
    private void UpdateRevertLabel( )
    {
        var remaining = AutoRevertCount - operationCount;
        var visible = AutoRevert
            && ShowRevertCount
            && canvas.DrawingAttributes.Mode == InkCanvasNextMode.EraseArea
            && remaining > 0;

        canvas.EraserLabel = visible ? remaining.ToString( ) : null;
    }
}
