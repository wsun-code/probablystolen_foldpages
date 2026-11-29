using System;
using System.Collections.Generic;

namespace FoldPages
{
    /// <summary>
    /// 原版记着上一轮的 row 行高/列宽，于是折叠最高页后其余页仍被旧行高撑住、窗口高度
    /// 不收缩。这里把整行的 requested 尺寸清零（反射面在 Reflect），再让 row 从自然尺寸重算。
    /// 只动布局字段，不碰库存/物品/存档。
    /// </summary>
    internal static class FoldUnpin
    {
        private const int MaxDepth = 64;

        internal static void ResetRow(RowState rowState)
        {
            try
            {
                if (rowState?.Row == null)
                {
                    return;
                }

                IReadOnlyList<MachineryPanel> panels = rowState.Row.Panels;
                for (int i = 0; i < panels.Count; i++)
                {
                    MachineryPanel panel = panels[i];
                    if (panel == null)
                    {
                        continue;
                    }

                    Reflect.ClearRequestedSize(panel);
                    ResetElement(panel.content, 0);
                }
            }
            catch (Exception e)
            {
                Log.Error("unpin row sizes", e);
            }
        }

        private static void ResetElement(PixelElement element, int depth)
        {
            if (element == null || depth > MaxDepth)
            {
                return;
            }

            switch (element)
            {
                case MachineryIntake intake:
                    Reflect.ClearRequestedSize(intake);
                    ResetElement(intake.content, depth + 1);
                    return;

                case MachineryStack stack:
                    Reflect.ClearRequestedSize(stack);
                    IReadOnlyList<PixelElement> elements = stack.elements;
                    if (elements != null)
                    {
                        for (int i = 0; i < elements.Count; i++)
                        {
                            ResetElement(elements[i], depth + 1);
                        }
                    }

                    return;

                case MachineryTabs tabs:
                    Reflect.ClearRequestedSize(tabs);
                    int count = tabs.count;
                    for (int i = 0; i < count; i++)
                    {
                        ResetElement(tabs.GetPage(i), depth + 1);
                    }

                    return;

                case MachineryPanel panel:
                    Reflect.ClearRequestedSize(panel);
                    ResetElement(panel.content, depth + 1);
                    return;

                case MachineryText text:
                    Reflect.ClearRequestedSize(text);
                    return;

                case MachinerySlider slider:
                    Reflect.ClearRequestedSize(slider);
                    return;

                case MachineryRangeSlider rangeSlider:
                    Reflect.ClearRequestedSize(rangeSlider);
                    return;

                case MachineryProgressBar progressBar:
                    Reflect.ClearRequestedSize(progressBar);
                    return;
            }
        }
    }
}
