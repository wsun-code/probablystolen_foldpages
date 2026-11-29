using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace FoldPages
{
    internal static class FoldRegistry
    {
        internal const string TagName = "PAGEFOLD_COLLAPSED_STRING";

        private static readonly ConditionalWeakTable<MachineryPanelRow, RowState> Rows =
            new ConditionalWeakTable<MachineryPanelRow, RowState>();

        private static readonly ConditionalWeakTable<MachineryPanel, PanelState> Panels =
            new ConditionalWeakTable<MachineryPanel, PanelState>();

        private static readonly HashSet<string> Blacklist = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "toolbox",
            "expedition_box",
            "crafting_table",
            "workbench",
            "crafting_bench"
        };

        internal static bool TryGetRow(MachineryPanelRow row, out RowState state)
        {
            return Rows.TryGetValue(row, out state);
        }

        internal static bool TryGetPanel(MachineryPanel panel, out PanelState state)
        {
            return Panels.TryGetValue(panel, out state);
        }

        internal static void OnWindowShown(GameItem item, PixelWindow window)
        {
            try
            {
                Ensure(item, window);
            }
            catch (Exception e)
            {
                Log.Error("install fold UI", e);
            }
        }

        internal static void OnWindowHidden(GameItem item, PixelWindow window)
        {
            try
            {
                Save(item, window);
            }
            catch (Exception e)
            {
                Log.Error("save fold state", e);
            }
        }

        private static RowState Ensure(GameItem item, PixelWindow window)
        {
            if (item == null || window == null)
            {
                return null;
            }

            if (window.style != WindowStyle.Machinery || window != item.contentWindow)
            {
                return null;
            }

            if (!(window.childElement is MachineryPanelRow row))
            {
                return null;
            }

            if (row.columns != 0)
            {
                return null;
            }

            string identifier = item.identifier;
            if (!string.IsNullOrEmpty(identifier) && Blacklist.Contains(identifier))
            {
                return null;
            }

            if (Rows.TryGetValue(row, out RowState existing))
            {
                existing.Window = window;
                existing.Item = item;

                // 无折叠页时保留原版打开窗口的尺寸行为，避免窗口在重开时无谓地变化。
                try
                {
                    if (HasFolded(existing))
                    {
                        FoldUnpin.ResetRow(existing);
                        row.Validate();
                        row.Validate();
                    }
                }
                catch (Exception e)
                {
                    Log.Error("relayout on reopen", e);
                }

                return existing;
            }

            int visible = 0;
            var labeled = new List<MachineryPanel>();
            for (int i = 0; i < row.Panels.Count; i++)
            {
                MachineryPanel panel = row.Panels[i];
                if (panel == null || panel.isHidden)
                {
                    continue;
                }

                visible++;
                if (panel.label != null)
                {
                    labeled.Add(panel);
                }
            }

            if (visible < 2 || labeled.Count == 0)
            {
                return null;
            }

            ModEntry.EnsureHoverObject();

            var rowState = new RowState
            {
                Row = row,
                Window = window,
                Item = item
            };
            Rows.Add(row, rowState);

            var roleCounts = new Dictionary<string, int>(StringComparer.Ordinal);
            for (int i = 0; i < row.Panels.Count; i++)
            {
                MachineryPanel panel = row.Panels[i];
                if (panel == null || panel.label == null || string.IsNullOrEmpty(panel.role))
                {
                    continue;
                }

                roleCounts.TryGetValue(panel.role, out int count);
                roleCounts[panel.role] = count + 1;
            }

            var usedKeys = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < row.Panels.Count; i++)
            {
                MachineryPanel panel = row.Panels[i];
                if (panel == null || panel.label == null)
                {
                    continue;
                }

                int labelWidth;
                try
                {
                    panel.label.Validate();
                    labelWidth = Mathf.Max(1, panel.label.widthPixels);
                }
                catch (Exception e)
                {
                    Log.Error("measure label", e);
                    labelWidth = MachineryStyle.LABEL_MIN_W;
                }

                string key = BuildKey(panel, i, roleCounts, usedKeys);
                var state = new PanelState
                {
                    Panel = panel,
                    Row = rowState,
                    Key = key,
                    LabelWidth = labelWidth
                };

                Panels.Add(panel, state);
                rowState.States.Add(state);

                try
                {
                    FoldLayout.Create(state);
                }
                catch (Exception e)
                {
                    Log.Error("create fold nodes for " + key, e);
                }

                try
                {
                    panel.SetMinWidth(FoldMetrics.ExpandedMinPageWidth(labelWidth));
                }
                catch (Exception e)
                {
                    Log.Error("set panel min width", e);
                }
            }

            ApplyTag(rowState);
            rowState.Restored = true;

            try
            {
                if (HasFolded(rowState))
                {
                    // 折叠最高页时剩余页必须回到自然高度，行高才会收缩；清掉 requested
                    // 后重算两遍（第二遍用恢复后的页宽算标题公式）。
                    FoldUnpin.ResetRow(rowState);
                    row.Validate();
                    row.Validate();
                }
                else
                {
                    // 仅让新增的展开页最小宽度进入 row 布局；不改变原版窗口高度。
                    row.Validate();
                }
            }
            catch (Exception e)
            {
                Log.Error("initial fold layout", e);
            }

            Log.Info("fold UI ready on " + (identifier ?? "<no id>") + ", pages=" + rowState.States.Count);
            return rowState;
        }

        private static string BuildKey(
            MachineryPanel panel,
            int index,
            Dictionary<string, int> roleCounts,
            HashSet<string> usedKeys)
        {
            string role = panel.role;
            string key = null;

            if (!string.IsNullOrEmpty(role)
                && role.IndexOf(',') < 0
                && !role.StartsWith("#", StringComparison.Ordinal)
                && roleCounts.TryGetValue(role, out int count)
                && count == 1)
            {
                key = role;
            }

            if (string.IsNullOrEmpty(key) || usedKeys.Contains(key))
            {
                key = "#" + index.ToString();
            }

            usedKeys.Add(key);
            return key;
        }

        private static void ApplyTag(RowState rowState)
        {
            try
            {
                GameItem item = rowState.Item;
                if (item == null || !item.IsTag(TagName))
                {
                    return;
                }

                string raw = item.GetTagReadonly(TagName).GetString();
                if (string.IsNullOrEmpty(raw))
                {
                    return;
                }

                var collapsed = new HashSet<string>(StringComparer.Ordinal);
                string[] tokens = raw.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < tokens.Length; i++)
                {
                    string token = tokens[i].Trim();
                    if (token.Length > 0)
                    {
                        collapsed.Add(token);
                    }
                }

                for (int i = 0; i < rowState.States.Count; i++)
                {
                    PanelState state = rowState.States[i];
                    state.Collapsed = collapsed.Contains(state.Key);
                }

                Log.Info("restored folded pages: " + raw);
            }
            catch (Exception e)
            {
                Log.Error("apply fold tag", e);
            }
        }

        private static void Save(GameItem item, PixelWindow window)
        {
            if (item == null || window == null || window != item.contentWindow)
            {
                return;
            }

            if (!(window.childElement is MachineryPanelRow row) || !Rows.TryGetValue(row, out RowState rowState))
            {
                return;
            }

            if (!rowState.Restored)
            {
                return;
            }

            var keys = new List<string>();
            for (int i = 0; i < rowState.States.Count; i++)
            {
                PanelState state = rowState.States[i];
                if (state.Collapsed)
                {
                    keys.Add(state.Key);
                }
            }

            if (keys.Count == 0)
            {
                if (item.IsTag(TagName))
                {
                    item.DisableTag(TagName);
                }
            }
            else
            {
                string value = string.Join(",", keys.ToArray());
                item.ModifyTag(TagName, tag => tag.Enable().SetString(value));
            }
        }

        internal static bool HasFolded(RowState rowState)
        {
            if (rowState?.States == null)
            {
                return false;
            }

            for (int i = 0; i < rowState.States.Count; i++)
            {
                if (rowState.States[i].Collapsed)
                {
                    return true;
                }
            }

            return false;
        }

        internal static void Toggle(PanelState state)
        {
            if (state?.Row?.Row == null)
            {
                return;
            }

            state.Collapsed = !state.Collapsed;
            Log.Info("fold " + state.Key + " -> " + (state.Collapsed ? "collapsed" : "expanded"));

            try
            {
                // 剩余页仍可能被旧行高撑住；清 requested 的机理与两遍 Validate 的原因见 FoldUnpin。
                FoldUnpin.ResetRow(state.Row);
                state.Row.Row.Validate();
                state.Row.Row.Validate();
            }
            catch (Exception e)
            {
                Log.Error("relayout after fold", e);
            }

            PixelWindow window = state.Row.Window;
            if (window?.handler != null && window.IsVisible())
            {
                try
                {
                    window.FixBounds();
                }
                catch (Exception e)
                {
                    Log.Error("fix window bounds", e);
                }
            }
        }

        /// <summary>
        /// 每帧悬停驱动。EventSystem 的 enter/exit 会因按钮突然显隐而抖动，故改用鼠标与
        /// 命中矩形的直接判定；按钮只负责接收点击。
        /// </summary>
        internal static void TickHover()
        {
            WindowsHandler handler = WindowsHandler.current;
            if (handler == null)
            {
                return;
            }

            List<PixelWindow> windows = handler.visibleWindows;
            if (windows == null)
            {
                return;
            }

            Vector2 mouse = Input.mousePosition;
            for (int i = 0; i < windows.Count; i++)
            {
                PixelWindow window = windows[i];
                if (window?.handler == null || !window.IsVisible())
                {
                    continue;
                }

                if (!(window.childElement is MachineryPanelRow row) || !Rows.TryGetValue(row, out RowState rowState))
                {
                    continue;
                }

                // 窗口可能刚被 EnsureFloatingDock 从 windowUICanvas 挪到 dockCanvas
                // （ScreenSpaceCamera），因此每帧按当前 Canvas 取相机；缓存会在停靠后失效。
                Camera camera = ResolveWindowCamera(window);
                for (int j = 0; j < rowState.States.Count; j++)
                {
                    FoldLayout.UpdateHover(rowState.States[j], mouse, camera);
                }
            }
        }

        private static Camera ResolveWindowCamera(PixelWindow window)
        {
            try
            {
                if (window?.handler == null)
                {
                    return null;
                }

                Canvas canvas = window.handler.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceCamera)
                {
                    return canvas.worldCamera;
                }
            }
            catch (Exception e)
            {
                Log.Error("resolve window canvas", e);
            }

            return null;
        }
    }
}
