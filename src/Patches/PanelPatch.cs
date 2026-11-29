using System;
using HarmonyLib;
using UnityEngine;

namespace FoldPages.Patches
{
    /// <summary>
    /// 折叠页的真实绘制高度来自 row 在布局末尾传回的 (列宽, 行高)。面板 Validate 时
    /// row 还没算完本轮行高，只能先记下目标尺寸，postfix 再用它画折条。
    /// </summary>
    [HarmonyPatch(typeof(MachineryPanel), nameof(MachineryPanel.ResizePixels))]
    internal static class MachineryPanelResizePatch
    {
        [HarmonyPrefix]
        private static void CaptureTargetSize(MachineryPanel __instance, int width, int height)
        {
            try
            {
                if (FoldRegistry.TryGetPanel(__instance, out PanelState state))
                {
                    state.LastRequestedWidth = width;
                    state.LastRequestedHeight = height;
                }
            }
            catch (Exception e)
            {
                Log.Error("capture panel target size", e);
            }
        }
    }

    /// <summary>
    /// 按折叠状态在原版 Validate 之后改画。这里绝不能抛异常，否则会打断 row 的整轮布局。
    /// </summary>
    [HarmonyPatch(typeof(MachineryPanel), nameof(MachineryPanel.Validate))]
    internal static class MachineryPanelValidatePatch
    {
        [HarmonyPostfix]
        private static void ApplyFoldLayout(MachineryPanel __instance)
        {
            try
            {
                if (FoldRegistry.TryGetPanel(__instance, out PanelState state))
                {
                    FoldLayout.Apply(state);
                }
            }
            catch (Exception e)
            {
                Log.Error("panel validate fold layout", e);
            }
        }
    }
}
