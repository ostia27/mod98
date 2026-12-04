using System;
using DesktopSurvivors.Items.Passives;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(PassiveItem), nameof(PassiveItem.RevertEffect))]
internal static class PassivePatch
{
    [HarmonyPostfix]
    private static void Postfix(PassiveItem __instance)
    {
        if (__instance is not ModPassive passive)
            return;

        try
        {
            passive.OnReverted();
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"passive '{passive.GetType().FullName}' OnReverted failed: {e.Message}");
        }
    }
}
