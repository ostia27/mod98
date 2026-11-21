using System;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(Clickable_Door), nameof(Clickable_Door.SetDoorType))]
internal static class ClickableDoorPatch
{
    [HarmonyPrefix]
    private static void Prefix(ref ZoneManager.ZoneIDs zoneID)
    {
        try
        {
            zoneID = ZoneRegistry.ArtZoneOf(zoneID);
        }
        catch (Exception)
        {
        }
    }
}
