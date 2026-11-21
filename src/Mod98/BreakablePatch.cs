using System;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(Breakable), "GetBreakableTypes")]
internal static class BreakablePatch
{
    [HarmonyPrefix]
    private static void Prefix(out ZoneManager.ZoneIDs? __state)
    {
        __state = null;

        try
        {
            ZoneManager.ZoneIDs zone = GameManager.currentZone;
            ZoneManager.ZoneIDs artZone = ZoneRegistry.ArtZoneOf(zone);
            if (artZone == zone)
                return;

            GameManager.currentZone = artZone;
            __state = zone;
        }
        catch (Exception)
        {
        }
    }

    [HarmonyFinalizer]
    private static void Finalizer(ZoneManager.ZoneIDs? __state)
    {
        try
        {
            if (__state is null)
                return;

            GameManager.currentZone = __state.Value;
        }
        catch (Exception)
        {
        }
    }
}
