using System.Windows.Input;

namespace InkCanvasNext;

// 笔杆按钮状态：按笔擦除尚未接入自绘管线，按住笔杆期间不产生墨迹
public partial class InkCanvasNext
{
    private bool barrelPressed;

    private void CanvasPreviewStylusButtonDown(object o, StylusButtonEventArgs e)
    {
        if (e.StylusDevice is not { } device || InputArbiter.KindOf(device) != InputKind.Stylus)
        {
            return;
        }

        if (e.StylusButton.Guid == StylusPointProperties.BarrelButton.Id)
        {
            barrelPressed = true;
        }
    }

    private void CanvasPreviewStylusButtonUp(object o, StylusButtonEventArgs e)
    {
        if (e.StylusDevice is not { } device || InputArbiter.KindOf(device) != InputKind.Stylus)
        {
            return;
        }

        if (e.StylusButton.Guid == StylusPointProperties.BarrelButton.Id)
        {
            barrelPressed = false;
        }
    }

    private bool BeginBarrelErase(bool inverted)
    {
        return options.Pen.BarrelErase && barrelPressed && !IsReadOnly;
    }

    private void EndPenContact( )
    {
        PenInverted = false;
    }
}
