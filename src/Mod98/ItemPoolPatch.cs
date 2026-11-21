using System;
using DesktopSurvivors.Pools;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(AllItemPool), nameof(AllItemPool.Reset))]
internal static class ItemPoolPatch
{
    [HarmonyPostfix]
    private static void Postfix(AllItemPool __instance)
    {
        try
        {
            ApiState.Instance.AddRegisteredItems(__instance);
        }
        catch (Exception)
        {
        }
    }
}
