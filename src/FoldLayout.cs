using System;
using UnityEngine;

namespace FoldPages
{
    /// <summary>
    /// 折叠页的绘制与命中。坐标沿用 MachineryStyle.Place 的“左上角 + 向下 y”约定；
    /// 节点挂在 panel.handler 下，绕过原版的标签/内容布局。
    /// </summary>
    internal static class FoldLayout
    {
        // 配色取自 assets/*.svg：底色 #262626，图案 #D9D9D9；hover 用原版标签的黄色强调。
        private static readonly Color BlockNormal = MachineryStyle.Hex("262626");
        private static readonly Color BlockHover = MachineryStyle.Hex("3a3a3a");
        private static readonly Color GlyphNormal = MachineryStyle.VALUE_TEXT;
        private static readonly Color GlyphHover = MachineryStyle.TAB_TEXT_HOVER;

        /// <summary>
        /// 自建节点一次创建，之后只切 active 不销毁重建；创建顺序即渲染顺序，
        /// 后来者压在原版 plate 之上。
        /// </summary>
        internal static void Create(PanelState state)
        {
            if (state == null || state.Panel == null || state.Panel.handler == null)
            {
                return;
            }

            try
            {
                TreeNodeRender handler = state.Panel.handler;

                state.HoverNode = NewNode(handler, "FoldHoverArea");
                if (state.HoverNode != null && state.HoverNode.image != null)
                {
                    state.HoverNode.image.enabled = false;
                    state.HoverNode.image.raycastTarget = false;
                }

                state.FillNode = NewNode(handler, "FoldStripFill");
                if (state.FillNode != null && state.FillNode.image != null)
                {
                    MachineryStyle.SetFlat(state.FillNode, MachineryStyle.PANEL);
                    state.FillNode.image.raycastTarget = false;
                }
                HideNode(state.FillNode);

                state.StripWrap = NewNode(handler, "FoldStripLabel");
                if (state.StripWrap != null && state.StripWrap.image != null)
                {
                    state.StripWrap.image.enabled = false;
                    state.StripWrap.image.raycastTarget = false;
                }
                HideNode(state.StripWrap);

                state.StripLabel = CreateLabelCopy(state.Panel);
                if (state.StripLabel != null && state.StripLabel.handler != null)
                {
                    state.StripLabel.handler.SetParent(state.StripWrap);
                    state.StripLabel.handler.rectTransform.anchoredPosition = Vector2.zero;
                    state.StripLabel.Validate();
                }

                state.MinusNode = CreateButton(state, FoldGlyphKind.Minus, out state.MinusGlyph);
                state.PlusNode = CreateButton(state, FoldGlyphKind.Plus, out state.PlusGlyph);
            }
            catch (Exception e)
            {
                Log.Error("create fold nodes", e);
            }
        }

        internal static void Apply(PanelState state)
        {
            if (state == null || state.Panel == null || state.Panel.handler == null)
            {
                return;
            }

            try
            {
                if (state.Collapsed)
                {
                    ApplyFolded(state);
                }
                else
                {
                    ApplyExpanded(state);
                }
            }
            catch (Exception e)
            {
                Log.Error("apply fold layout", e);
            }
        }

        private static void ApplyExpanded(PanelState state)
        {
            MachineryPanel panel = state.Panel;

            if (panel.label != null && panel.label.handler != null)
            {
                panel.label.handler.gameObject.SetActive(true);
            }

            SetContentVisible(panel, true);

            HideNode(state.FillNode);
            HideNode(state.StripWrap);
            HideNode(state.PlusNode);
            HideNode(state.MinusNode);

            TreeNodeRender plate = Reflect.Plate(panel);
            if (plate != null && plate.image != null)
            {
                plate.image.enabled = true;
            }

            int width = Mathf.Max(1, panel.widthPixels);
            Place(state.HoverNode, 0, 0, width, FoldMetrics.LabelBandHeight);
            ShowNode(state.HoverNode);

            Place(
                state.MinusNode,
                FoldMetrics.ButtonMargin,
                FoldMetrics.ButtonMargin,
                FoldMetrics.ButtonSize,
                FoldMetrics.ButtonSize);
            if (state.MinusNode != null && state.MinusNode.rectTransform != null)
            {
                state.MinusNode.rectTransform.SetAsLastSibling();
            }


        }

        private static void ApplyFolded(PanelState state)
        {
            MachineryPanel panel = state.Panel;
            RowState row = state.Row;

            if (panel.label != null && panel.label.handler != null)
            {
                panel.label.handler.gameObject.SetActive(false);
            }

            SetContentVisible(panel, false);

            int labelWidth = Mathf.Max(1, state.LabelWidth);
            int minHeight = FoldMetrics.FoldedMinHeight(labelWidth);
            int width = Mathf.Max(FoldMetrics.BaseStripWidth, row != null ? row.TargetStripWidth : FoldMetrics.BaseStripWidth);
            int drawHeight = Mathf.Max(minHeight, state.LastRequestedHeight);

            TreeNodeRender plate = Reflect.Plate(panel);
            if (plate != null)
            {
                MachineryStyle.Place(plate, 0, 0, width, drawHeight);
                if (plate.image != null)
                {
                    plate.image.enabled = true;
                }
            }

            if (width > 2 && drawHeight > 2)
            {
                Place(state.FillNode, 1, 1, width - 2, drawHeight - 2);
                ShowNode(state.FillNode);
            }
            else
            {
                HideNode(state.FillNode);
            }

            ShowNode(state.StripWrap);
            if (state.StripWrap != null && state.StripLabel != null && state.StripLabel.handler != null)
            {
                state.StripLabel.Validate();
                int copyWidth = Mathf.Max(1, state.StripLabel.widthPixels);
                MachineryStyle.Place(state.StripWrap, 0, 0, copyWidth, MachineryStyle.LABEL_H);
                CenterRotated(state.StripWrap, panel, plate, width, drawHeight);
            }

            Place(
                state.PlusNode,
                FoldMetrics.ControlColumnLeft(width),
                FoldMetrics.ButtonMargin,
                FoldMetrics.ButtonSize,
                FoldMetrics.ButtonSize);
            HideNode(state.MinusNode);

            Place(state.HoverNode, 0, 0, width, drawHeight);
            ShowNode(state.HoverNode);



            // 让 row 的行列计算看到“折条宽 + 折条最小高”，实际绘制高度仍是 row 行高。
            Reflect.SetPanelWidth(panel, width);
            Reflect.SetPanelHeight(panel, minHeight);
        }

        /// <summary>
        /// 隐藏内容区。注意不要直接 SetActive(content.handler)：库存自己的 Validate 会
        /// 重新激活自己；失活它的父节点 panel.inner 才稳定。
        /// </summary>
        private static void SetContentVisible(MachineryPanel panel, bool visible)
        {
            try
            {
                PixelElement content = panel.content;
                if (content == null)
                {
                    return;
                }

                TreeNodeRender handler = content.handler;
                if (handler == null || handler.parent == null)
                {
                    return;
                }

                TreeNodeRender inner = handler.parent;
                GameObject go = inner.gameObject;
                if (go != null && go.activeSelf != visible)
                {
                    go.SetActive(visible);
                }
            }
            catch (Exception e)
            {
                Log.Error("content visibility", e);
            }
        }

        private static MachineryLabel CreateLabelCopy(MachineryPanel panel)
        {
            try
            {
                string text = panel.label?.GetText();
                if (!string.IsNullOrEmpty(text))
                {
                    return new MachineryLabel(text);
                }

                Sprite icon = Reflect.LabelIcon(panel.label);
                if (icon != null)
                {
                    return MachineryLabel.Icon(icon);
                }

                return new MachineryLabel(panel.role ?? string.Empty);
            }
            catch (Exception e)
            {
                Log.Error("create label copy", e);
                return new MachineryLabel(string.Empty);
            }
        }

        private static TreeNodeRender CreateButton(
            PanelState state,
            FoldGlyphKind kind,
            out TreeNodeRender glyphNode)
        {
            glyphNode = null;
            try
            {
                bool minus = kind == FoldGlyphKind.Minus;
                TreeNodeRender block = NewNode(state.Panel.handler, minus ? "FoldMinus" : "FoldPlus");
                if (block == null)
                {
                    return null;
                }

                MachineryStyle.SetFlat(block, BlockNormal);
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
                HideNode(block);
                block.rectTransform.SetAsLastSibling();
                return block;
            }
            catch (Exception e)
            {
                Log.Error("create toggle button", e);
                return null;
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

            Sprite sprite = FoldGlyphs.Get(kind);
            if (sprite == null)
            {
                Log.WarnOnce("fold-glyph-missing", "fold glyph sprite unavailable; button has no icon");
                return null;
            }

            TreeNodeRender glyph = NewNode(
                block,
                kind == FoldGlyphKind.Minus ? "FoldMinusGlyph" : "FoldPlusGlyph");
            if (glyph == null || glyph.image == null)
            {
                return null;
            }

            MachineryStyle.SetSimple(glyph, sprite, GlyphNormal);
            glyph.image.raycastTarget = false;
            MachineryStyle.Place(glyph, 0, 0, FoldMetrics.ButtonSize, FoldMetrics.ButtonSize);
            glyph.rectTransform.SetAsLastSibling();
            return glyph;
        }

        /// <summary>
        /// 把旋转 90° 的标签容器放在折条中心。用世界角点求包围盒中心，避免依赖
        /// TreeNodeRender prefab 的 pivot 取值。
        /// </summary>
        private static void CenterRotated(
            TreeNodeRender node,
            MachineryPanel panel,
            TreeNodeRender plate,
            int width,
            int height)
        {
            if (node == null || node.rectTransform == null || panel == null || panel.handler == null)
            {
                return;
            }

            try
            {
                RectTransform parent = panel.handler.rectTransform;
                RectTransform rect = node.rectTransform;
                rect.localRotation = Quaternion.Euler(0f, 0f, 90f);

                Vector3 target;
                if (plate != null && plate.rectTransform != null)
                {
                    Vector3[] plateCorners = new Vector3[4];
                    plate.rectTransform.GetWorldCorners(plateCorners);
                    target = parent.InverseTransformPoint((plateCorners[0] + plateCorners[2]) * 0.5f);
                }
                else
                {
                    target = new Vector3(width * 0.5f, height * -0.5f, 0f);
                }

                rect.anchoredPosition = Vector2.zero;
                Vector3[] corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Vector3 center = parent.InverseTransformPoint((corners[0] + corners[2]) * 0.5f);
                rect.anchoredPosition += new Vector2(target.x - center.x, target.y - center.y);
            }
            catch (Exception e)
            {
                Log.Error("center rotated label", e);
            }
        }

        internal static void UpdateHover(PanelState state, Vector2 mouse, Camera camera)
        {
            if (state == null || state.Panel == null || state.Panel.handler == null)
            {
                return;
            }

            bool inside = false;
            TreeNodeRender hover = state.HoverNode;
            if (hover != null && hover.rectTransform != null && hover.gameObject != null && hover.gameObject.activeInHierarchy)
            {
                try
                {
                    inside = RectTransformUtility.RectangleContainsScreenPoint(
                        hover.rectTransform, mouse, camera);
                }
                catch (Exception e)
                {
                    Log.Error("hover hit test", e);
                }
            }

            if (state.Collapsed)
            {
                SetButtonVisible(state.MinusNode, false);
                SetButtonVisible(state.PlusNode, inside);
                if (inside)
                {
                    ApplyButtonColors(state.PlusNode, state.PlusGlyph, true);
                }
            }
            else
            {
                SetButtonVisible(state.PlusNode, false);
                SetButtonVisible(state.MinusNode, inside);
                if (inside)
                {
                    ApplyButtonColors(state.MinusNode, state.MinusGlyph, true);
                }
            }
        }

        private static void SetButtonVisible(TreeNodeRender node, bool visible)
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

        private static void ApplyButtonColors(TreeNodeRender node, TreeNodeRender glyph, bool hovered)
        {
            if (node != null && node.image != null)
            {
                node.image.color = hovered ? BlockHover : BlockNormal;
            }

            if (glyph != null && glyph.image != null)
            {
                glyph.image.color = hovered ? GlyphHover : GlyphNormal;
            }
        }

        /// <summary>
        /// 折条外宽的目标值：使行宽不小于标题所需宽度，标题栏才能随折叠收缩又不被
        /// 挤压省略，同时右侧页面仍按 row 的 1px 分隔紧贴折条。
        /// </summary>
        internal static int ComputeTargetStripWidth(RowState state)
        {
            if (state?.Row == null || state.Window == null)
            {
                return FoldMetrics.BaseStripWidth;
            }

            if (state.Row.columns != 0)
            {
                // 作用域只包含单行窗口；多行窗口的行宽不是简单求和，公式不成立。
                return FoldMetrics.BaseStripWidth;
            }

            int visible = 0;
            int folded = 0;
            long expandedWidth = 0;

            var panels = state.Row.Panels;
            for (int i = 0; i < panels.Count; i++)
            {
                MachineryPanel panel = panels[i];
                if (panel == null || panel.isHidden)
                {
                    continue;
                }

                visible++;
                if (FoldRegistry.TryGetPanel(panel, out PanelState ps) && ps.Collapsed)
                {
                    folded++;
                }
                else
                {
                    expandedWidth += Mathf.Max(0, panel.widthPixels);
                }
            }

            if (folded <= 0)
            {
                return FoldMetrics.BaseStripWidth;
            }

            int titleWidth = MeasureTitle(state);
            int titleNeeded = 0;
            if (state.Window.hasTitle && titleWidth > 0)
            {
                int occupied = 2;
                if (state.Window.canMove || state.Window.closeCallback != null)
                {
                    occupied += MachineryStyle.CLOSE_SIZE + 2;
                }

                occupied += Reflect.HeaderButtonsOccupied(state.Window);
                titleNeeded = titleWidth + 2 * occupied;
            }

            int separators = Mathf.Max(0, visible - 1);
            long deficit = (long)titleNeeded - separators - expandedWidth;
            if (deficit <= 0)
            {
                return FoldMetrics.BaseStripWidth;
            }

            long perStrip = (deficit + folded - 1) / folded; // ceil
            if (perStrip > 100000)
            {
                perStrip = 100000; // 防病态标题撑出整数范围；正常名字远低于此
            }

            return Mathf.Max(FoldMetrics.BaseStripWidth, (int)perStrip);
        }

        private static int MeasureTitle(RowState state)
        {
            string title = state.Window?.titleString;
            if (string.IsNullOrEmpty(title) || !state.Window.hasTitle)
            {
                return 0;
            }

            if (state.CachedTitle == title && state.CachedTitleWidth > 0)
            {
                return state.CachedTitleWidth;
            }

            int width = 0;
            TreeNodeRender titleNode = Reflect.TitleText(state.Window);
            if (titleNode != null)
            {
                try
                {
                    width = MachineryStyle.TextWidth(titleNode);
                }
                catch (Exception e)
                {
                    Log.Error("measure window title", e);
                }
            }

            if (width <= 0)
            {
                width = title.Length * MachineryStyle.TITLE_SIZE;
            }

            if (width > 0)
            {
                state.CachedTitle = title;
                state.CachedTitleWidth = width;
            }

            return width;
        }

        private static TreeNodeRender NewNode(TreeNodeRender parent, string name)
        {
            TreeNodeRender node = TreeNodeRender.Instantiate();
            if (node == null)
            {
                return null;
            }

            if (parent != null)
            {
                node.SetParent(parent);
            }

            node.gameObject.name = name;
            return node;
        }

        private static void Place(TreeNodeRender node, int x, int y, int width, int height)
        {
            if (node == null)
            {
                return;
            }

            MachineryStyle.Place(node, x, y, Mathf.Max(0, width), Mathf.Max(0, height));
        }

        private static void ShowNode(TreeNodeRender node)
        {
            if (node != null && node.gameObject != null && !node.gameObject.activeSelf)
            {
                node.gameObject.SetActive(true);
            }
        }

        private static void HideNode(TreeNodeRender node)
        {
            if (node != null && node.gameObject != null && node.gameObject.activeSelf)
            {
                node.gameObject.SetActive(false);
            }
        }
    }
}
