using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace LightBoard;

public partial class MainWindow
{
    private bool moreExpandedByHelp;
    private HelpVisual? helpVisual;

    private HelpVisual CreateHelpVisual( )
    {
        // 掌擦触点数在设置中二选一：并拢平移的可用指位与擦除起点随之变化
        var palmMin = SettingsStore.Current.EffectivePalmEraseFingers == InkCanvasNext.InkCanvasNextOptions.PalmEraseFingersMin;
        var (panText, eraseText) = palmMin ? ("三指", "四指") : ("三/四指", "五指");

        // 色块没有文字标签，只在当前画笔的色块上标注；帮助打开时按钮标签已强制显示，
        // 文字与标签重复的按钮不再逐条标注
        var penNotes = ColorRow.Children
            .OfType<RadioButton>( )
            .Where(radio => radio.GroupName == ToolValue.ColorGroup && radio.IsChecked == true)
            .Select(radio => new HelpNote(radio, "画笔"))
            .ToArray( );

        return new HelpVisual(
            MainGrid,
            [
                [
                    new(MoreButton, "文件"),
                    new(SwitchOutButton, "切换窗口"),
                ],
                [
                    // 主工具栏两行同组：标签都排在工具栏上方，下排按钮的箭头跨过上排
                    new(ThicknessSlider, "粗细"),
                    new(ShapeBar.MoreShapesToggle, "更多形状"),
                    .. penNotes,
                    new(HighlighterToggle, "荧光笔（仅黄色）"),
                    new(LaserPenToggle, "激光笔（仅红色）"),
                    new(MoreToggle, "展开 / 收起"),
                ],
                [
                    new(CollapseExpandButton, "收起 / 展开工具栏"),
                    new(AllPageToggle, "页码（点击预览）"),
                ],
                [
                    new(CloneButton, "克隆（点击后在目标位置图章）"),
                    new(SelectionStyleToggle, "颜色与粗细"),
                    new(SelectionColorBar, "颜色"),
                    new(SelectionThicknessSlider, "粗细"),
                ],
                [
                    // 视频展台工具栏只在展台页显示，其余页目标不可见、自动跳过
                    new(CameraDeviceBox, "选择摄像头"),
                    new(CameraFormatBox, "分辨率与帧率"),
                    new(CameraBrightnessSlider, "亮度"),
                    new(CameraRotateButton, "旋转 90°"),
                    new(CameraMirrorButton, "镜像"),
                    new(CameraFreezeButton, "冻结画面"),
                    new(CameraPhotoButton, "拍照"),
                    new(CameraSettingsButton, "摄像头设置"),
                    new(CameraCloseButton, "关闭展台"),
                ],
            ],
            new HelpCardRow($"{panText}并拢平移", "张开各指独立书写", $"{eraseText}并拢同样有效", palmMin ? 4 : 5),
            [
                "手指逐个落下时按当前工具书写，同时并拢才移动画布",
                "线擦与形状工具下，多指各自独立，不移动画布",
                "图章轻点落章；多指轻点在各自位置落章",
                "Ctrl + 滚轮缩放，Alt + 滚轮横向滚动",
                "已选中的按钮再次点击可取消",
                "双击形状按钮保持选择",
            ]
        );
    }

    private void HelpClick(object o, RoutedEventArgs e)
    {
        var isChecked = HelpMenu.IsChecked;

        // 帮助模式强制显示按钮标签：标签足以说明功能的按钮不再重复标注，关闭帮助后还原用户设置
        ForceToolLabels(isChecked);

        // 标注覆盖主工具栏两行，展开后才有上排按钮；关闭帮助时还原打开前的展开状态
        if (isChecked)
        {
            moreExpandedByHelp = MoreToggle.IsChecked != true;
            if (moreExpandedByHelp)
            {
                ApplyMoreToggle(true);
            }
        }
        else if (moreExpandedByHelp)
        {
            moreExpandedByHelp = false;
            if (MoreToggle.IsChecked == true)
            {
                ApplyMoreToggle(false);
            }
        }

        // 色块标注跟随当前画笔，每次打开帮助时按最新状态重建
        if (helpVisual is not null)
        {
            HelpLayer.Children.Remove(helpVisual);
            helpVisual = null;
        }

        if (isChecked)
        {
            helpVisual = CreateHelpVisual( );
            HelpLayer.Children.Add(helpVisual);
        }

        HelpLayer.Visibility = isChecked ? Visibility.Visible : Visibility.Collapsed;
    }
}
