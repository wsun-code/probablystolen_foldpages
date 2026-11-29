using System.Collections.Generic;
using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 一个 row（机器窗口的页面行）的折叠状态。挂在 row 上，随 row 销毁回收，
    /// 读档时无需手动清空。
    /// </summary>
    internal sealed class RowState
    {
        internal MachineryPanelRow Row;
        internal PixelWindow Window;
        internal GameItem Item;

        /// <summary>按 row.Panels 顺序排列的、带标签因而可折叠的页面。</summary>
        internal readonly List<PanelState> States = new List<PanelState>();

        /// <summary>是否已从物品 tag 恢复过；同一会话重开窗口不再覆盖当前折叠状态。</summary>
        internal bool Restored;

        /// <summary>标题公式算出的折条外宽，由 row 前缀在布局前刷新。</summary>
        internal int TargetStripWidth = FoldMetrics.BaseStripWidth;

        /// <summary>标题宽缓存，避免每次 Validate 都触发 TMP ForceMeshUpdate。</summary>
        internal string CachedTitle;
        internal int CachedTitleWidth = -1;
    }

    /// <summary>
    /// 一个可折叠页面的运行时状态：折叠标志、尺寸缓存，以及附加在原版节点树上的自建节点。
    /// </summary>
    internal sealed class PanelState
    {
        internal MachineryPanel Panel;
        internal RowState Row;

        /// <summary>持久化键：role 唯一时用 role（跨读档稳定），否则 "#索引"。</summary>
        internal string Key;

        internal bool Collapsed;

        internal int LabelWidth;

        /// <summary>ResizePixels 传入的目标尺寸；折条的实际绘制高度取这里的行高。</summary>
        internal int LastRequestedWidth;
        internal int LastRequestedHeight;

        /// <summary>整条标签区（展开）或整条折条（折叠）的鼠标命中矩形。</summary>
        internal TreeNodeRender HoverNode;

        /// <summary>折条内部的纯色填充；边框由页面 plate 的 BevelFrame 提供。</summary>
        internal TreeNodeRender FillNode;

        internal TreeNodeRender StripWrap;
        internal MachineryLabel StripLabel;

        internal TreeNodeRender MinusNode;
        internal TreeNodeRender MinusGlyph;
        internal TreeNodeRender PlusNode;
        internal TreeNodeRender PlusGlyph;
    }
}
