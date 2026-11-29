using System;
using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 折叠按钮：面板与图案节点的创建、显隐与配色。位置与尺寸由 FoldLayout 决定，
    /// 视觉参数来自 FoldTheme。
    /// </summary>
    internal static class FoldButton
    {
        internal static TreeNodeRender Create(
            PanelState state,
            FoldGlyphKind kind,
            out TreeNodeRender glyphNode)
        {
            glyphNode = null;
            try
            {
                bool minus = kind == FoldGlyphKind.Minus;
                TreeNodeRender block = FoldNodes.NewNode(
                    state.Panel.handler,
                    minus ? "FoldMinus" : "FoldPlus");
                if (block == null)
                {
                    return null;
                }

                MachineryStyle.SetSimple(block, FoldTextures.Face(), FoldTheme.Tile);
                block.InitEventHandler();
                block.eventHandler.mouseClickFunc.Add(_ =>
                {
                    try
                    {
                        FoldRegistry.Toggle(state);
                    }
                    catch (Exception e)
                    {
                        Log.Error("toggle fold", e);
                    }

                    return true;
                });

                glyphNode = CreateGlyph(block, kind);

                MachineryStyle.Place(
                    block,
                    FoldMetrics.ButtonMargin,
                    FoldMetrics.ButtonMargin,
                    FoldMetrics.ButtonSize,
                    FoldMetrics.ButtonSize);
                FoldNodes.Hide(block);
                block.rectTransform.SetAsLastSibling();
                return block;
            }
            catch (Exception e)
            {
                Log.Error("create toggle button", e);
                return null;
            }
        }

        internal static void SetVisible(TreeNodeRender node, bool visible)
        {
            if (node == null || node.rectTransform == null || node.gameObject == null)
            {
                return;
            }

            if (visible)
            {
                if (!node.gameObject.activeSelf)
                {
                    node.gameObject.SetActive(true);
                    node.rectTransform.SetAsLastSibling();
                }
            }
            else if (node.gameObject.activeSelf)
            {
                node.gameObject.SetActive(false);
            }
        }

        internal static void ApplyColors(TreeNodeRender node, TreeNodeRender glyph, bool hovered)
        {
            if (node != null && node.image != null)
            {
                node.image.color = hovered ? FoldTheme.TileHover : FoldTheme.Tile;
            }

            if (glyph != null && glyph.image != null)
            {
                glyph.image.color = hovered ? FoldTheme.InkHover : FoldTheme.Ink;
            }
        }

        /// <summary>
        /// 图案是按钮块的子节点：纯白纹理 + 独立 tint，因此 hover 只改图案颜色，不动按钮底色。
        /// 纹理尺寸与按钮一致，不参与原版布局。
        /// </summary>
        private static TreeNodeRender CreateGlyph(TreeNodeRender block, FoldGlyphKind kind)
        {
            if (block == null)
            {
                return null;
            }

            Sprite sprite = FoldTextures.Get(kind);
            if (sprite == null)
            {
                Log.WarnOnce("fold-glyph-missing", "fold glyph sprite unavailable; button has no icon");
                return null;
            }

            TreeNodeRender glyph = FoldNodes.NewNode(
                block,
                kind == FoldGlyphKind.Minus ? "FoldMinusGlyph" : "FoldPlusGlyph");
            if (glyph == null || glyph.image == null)
            {
                return null;
            }

            MachineryStyle.SetSimple(glyph, sprite, FoldTheme.Ink);
            glyph.image.raycastTarget = false;
            MachineryStyle.Place(glyph, 0, 0, FoldMetrics.ButtonSize, FoldMetrics.ButtonSize);
            glyph.rectTransform.SetAsLastSibling();
            return glyph;
        }
    }
}
