using System;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch(typeof(RoomBorder), nameof(RoomBorder.ShowWalls))]
internal static class RoomBorderPatch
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
