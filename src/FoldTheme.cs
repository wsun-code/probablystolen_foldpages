using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 折叠按钮的视觉规范：配色、图案几何与面板切角。布局尺寸在 FoldMetrics；设计源是
    /// assets/minus.svg 与 assets/plus.svg（viewBox 10×10，1 单位 = 1 个 UI 像素）。
    /// </summary>
    internal static class FoldTheme
    {
        internal static readonly Color Tile = MachineryStyle.Hex("AAAAAA");
        internal static readonly Color TileHover = MachineryStyle.Hex("AAAAAA");

        internal static readonly Color Ink = MachineryStyle.Hex("242424");
        internal static readonly Color InkHover = MachineryStyle.Hex("242424");

        /// <summary>图案相对按钮边缘的内缩，单位像素。</summary>
        internal const int InkInset = 2;

        /// <summary>图案臂厚，单位像素。</summary>
        internal const int InkThickness = 2;

        /// <summary>面板四角整像素挖空的格数；0 为直角，像素风假圆角靠它实现。</summary>
        internal const int FaceCornerCut = 1;
    }
}
