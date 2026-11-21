using System;
using DesktopSurvivors.DesktopSurvivors.Managers;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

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
