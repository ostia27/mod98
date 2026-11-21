using System;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(WaveManager), nameof(WaveManager.GetRandomWave))]
internal static class WavePatch
{
    [HarmonyPostfix]
    private static void Postfix(ref WaveData __result)
    {
        try
        {
            if (WaveRegistry.TryPick(GameManager.currentZone, out WaveData wave))
                __result = wave;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"wave selection failed: {e.Message}");
        }
    }
}
