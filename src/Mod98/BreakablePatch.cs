using System;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// <c>Breakable.GetBreakableTypes</c> reads <c>GameManager.currentZone</c> instead of taking the zone as an
/// argument, so a mod zone would get an empty list and every piece of furniture would fall back to a barrel;
/// the zone is swapped for its art zone while the vanilla switch builds the list.
/// </summary>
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
            // Leave the zone untouched.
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
            // Restore the zone even if the generator threw.
        }
    }
}
