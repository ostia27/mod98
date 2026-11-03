using System;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// <see cref="RoomBorder.ShowWalls"/> picks the tileset row from a switch over the vanilla zone, so a mod zone
/// would draw the walls of row 0; a registered zone is redirected to its art zone.
/// </summary>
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
            // The vanilla switch handles the untouched id.
        }
    }
}
