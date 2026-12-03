using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Ink;

namespace LightBoard;

/// <summary>
/// 一次放映的批注：每张幻灯片一个墨迹集合，坐标与放映窗口一一对应
/// </summary>
internal sealed class SlideSession
{
    private readonly StrokeCollection[] slides;

    /// <summary>
    /// 按放映现场建会话并从磁盘恢复批注；幻灯片数变化时多余的页丢弃、缺少的页留空
    /// </summary>
    public SlideSession(SlideShowStart start)
    {
        FilePath = start.FilePath;
        slides = new StrokeCollection[Math.Max(start.Count, 1)];

        var saved = PresentationStore.Load(FilePath, slides.Length);
        for (var i = 0; i < slides.Length; i++)
        {
            slides[i] = saved is not null && i < saved.Count ? saved[i] : [];
        }
    }

    /// <summary>
    /// 演示文稿的完整路径，也是批注文件的来源
    /// </summary>
    public string FilePath { get; }

    public int Count => slides.Length;

    /// <summary>
    /// 当前页下标，0 基
    /// </summary>
    public int Index { get; private set; }

    public StrokeCollection Current => slides[Index];

    public IReadOnlyList<StrokeCollection> Slides => slides;

    public bool HasInk => slides.Any(slide => slide.Count > 0);

    /// <summary>
    /// 切到指定页；超出范围时夹到首末页
    /// </summary>
    public void MoveTo(int index)
    {
        Index = Math.Clamp(index, 0, slides.Length - 1);
    }
}
