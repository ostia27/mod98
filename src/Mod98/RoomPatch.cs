using System;
using DesktopSurvivors.DesktopSurvivors.Managers;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

/// <summary>
/// Draws the shop and chance rooms of a mod zone from its registered pool after the vanilla generator built the
/// room graph; a zone without a pool keeps every generated room type, and fight, boss and start rooms never change.
/// </summary>
[HarmonyPatch(typeof(RoomManager), nameof(RoomManager.GenerateRooms))]
internal static class RoomPatch
{
    [HarmonyPostfix]
    private static void Postfix(RoomManager __instance, ZoneData zoneData)
    {
        try
        {
            if (__instance.GeneratedRooms is null)
                return;

            foreach (RoomData? room in __instance.GeneratedRooms)
            {
                if (room is null)
                    continue;

                if (room.roomType is not (RoomData.RoomType.Shop or RoomData.RoomType.Chance))
                    continue;

                if (RoomRegistry.TryPick(zoneData.zoneID, out RoomData.RoomType type))
                    room.SetRoomType(type);
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"room pool failed: {e.Message}");
        }
    }
}
