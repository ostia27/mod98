using System;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// <see cref="Clickable_Door.SetDoorType"/> picks the door rectangle from a switch over the vanilla zone, so a
/// mod zone would get an empty source rectangle and an invisible door; a registered zone is redirected to its art zone.
/// </summary>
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
            // The vanilla switch handles the untouched id.
        }
    }
}
