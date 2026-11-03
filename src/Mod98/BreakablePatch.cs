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
    private static bool swapped;

    private static ZoneManager.ZoneIDs previousZone;

    [HarmonyPrefix]
    private static void Prefix()
    {
        swapped = false;

        try
        {
            ZoneManager.ZoneIDs artZone = ZoneRegistry.ArtZoneOf(GameManager.currentZone);
            if (artZone == GameManager.currentZone)
                return;

            previousZone = GameManager.currentZone;
            GameManager.currentZone = artZone;
            swapped = true;
        }
        catch (Exception)
        {
            swapped = false;
        }
    }

    [HarmonyFinalizer]
    private static void Finalizer()
    {
        try
        {
            if (!swapped)
                return;

            swapped = false;
            GameManager.currentZone = previousZone;
        }
        catch (Exception)
        {
            // A failed restore must not throw out of the room generator.
        }
    }
}
