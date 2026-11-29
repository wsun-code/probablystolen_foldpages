using System;
using HarmonyLib;

namespace FoldPages.Patches
{
    [HarmonyPatch(typeof(MachineryPanelRow), nameof(MachineryPanelRow.Validate))]
    internal static class MachineryPanelRowValidatePatch
    {
        [HarmonyPrefix]
        private static void ComputeStripWidth(MachineryPanelRow __instance)
        {
            try
            {
                if (FoldRegistry.TryGetRow(__instance, out RowState state))
                {
                    state.TargetStripWidth = FoldLayout.ComputeTargetStripWidth(state);
                }
            }
            catch (Exception e)
            {
                Log.Error("compute strip width", e);
            }
        }
    }
}
