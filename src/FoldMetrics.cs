using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 折叠布局的几何常量。数值须与原版标签区、关闭键的尺寸保持一致；改动会同时影响
    /// 展开页最小宽、折条最小高、按钮位置与标题公式。
    /// </summary>
    internal static class FoldMetrics
    {
        internal const int ButtonSize = 10;

        /// <summary>按钮到标签区上/下/左（展开）、上/左/右（折叠基准）的边距。</summary>
        internal const int ButtonMargin = 4;

        internal const int ButtonGap = 2;

        /// <summary>
        /// 标签牌一侧要让出的空间：边距 + 按钮 + 间距。标签居中，因此展开页最小宽与
        /// 折条最小高都是 2*SideSpace + 标签长。
        /// </summary>
        internal const int SideSpace = ButtonMargin + ButtonSize + ButtonGap; // 16

        /// <summary>折条基准外宽。取原版标签区高度，使折叠前后视觉厚度一致。</summary>
        internal const int BaseStripWidth = ButtonMargin + ButtonSize + ButtonMargin; // 18

        internal const int LabelBandHeight = MachineryStyle.CONTENT_Y; // 18

        internal const int SeparatorWidth = 1;

        /// <summary>
        /// 窗口标题栏被关闭键一侧占用的宽度；标题居中区窄于窗口宽 2×此值，折条加宽时按此反推。
        /// </summary>
        internal const int HeaderOccupied = 2 + MachineryStyle.CLOSE_SIZE + 2; // 20

        internal static int ExpandedMinPageWidth(int labelWidth)
        {
            return 2 * SideSpace + Mathf.Max(0, labelWidth);
        }

        internal static int FoldedMinHeight(int labelWidth)
        {
            return 2 * SideSpace + Mathf.Max(0, labelWidth);
        }

        /// <summary>
        /// 折条内按钮的左边缘。按钮与居中标签牌同处一列，故两者左边缘同为 (W-10)/2；
        /// 标题公式加宽折条时仍成立。
        /// </summary>
        internal static int ControlColumnLeft(int stripWidth)
        {
            return (Mathf.Max(BaseStripWidth, stripWidth) - MachineryStyle.LABEL_H) / 2; // (W-10)/2
        }
    }
}
