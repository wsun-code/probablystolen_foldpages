using System;
using HarmonyLib;

namespace FoldPages.Patches
{
    /// <summary>
    /// 借原版 Show 路径的公开入口安装折叠 UI 并从物品 tag 恢复状态（tag 与
    /// CONTENT_TABS_STRING 同构，不新增存档字段）。
    /// </summary>
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.RestoreContentTabsIfMine))]
    internal static class RestoreContentTabsPatch
    {
        [HarmonyPostfix]
        private static void InstallOrRestore(GameItem __instance, PixelWindow window)
        {
            try
            {
                FoldRegistry.OnWindowShown(__instance, window);
            }
            catch (Exception e)
            {
                Log.Error("restore fold state", e);
            }
        }
    }

    /// <summary>
    /// 窗口 Hide 与存档都会走到这里，把折叠页键写回物品 tag。
    /// </summary>
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.RememberContentWindowPositionIfMine))]
    internal static class RememberContentWindowPositionPatch
    {
        [HarmonyPostfix]
        private static void SaveFoldState(GameItem __instance, PixelWindow window)
        {
            try
            {
                FoldRegistry.OnWindowHidden(__instance, window);
            }
            catch (Exception e)
            {
                Log.Error("remember fold state", e);
            }
        }
    }
}
