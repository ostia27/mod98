using System;
using DesktopSurvivors.DesktopSurvivors.Managers;
using DesktopSurvivors.Managers;
using HarmonyLib;

namespace Mod98;

[HarmonyPatch]
internal static class LifecyclePatch
{
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.LoadAndBeginZone))]
    [HarmonyPostfix]
    private static void AfterLoadAndBeginZone(ZoneManager.ZoneIDs zoneID, ZoneManager.GameMode gameMode)
    {
        try
        {
            Api.Events.RaiseRunStarted(zoneID, gameMode);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"RunStarted failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.EndGame))]
    [HarmonyPrefix]
    private static void BeforeEndGame(out bool __state)
    {
        __state = GameManager.GameActive;
    }

    [HarmonyPatch(typeof(GameManager), nameof(GameManager.EndGame))]
    [HarmonyPostfix]
    private static void AfterEndGame(bool __state)
    {
        if (!__state)
            return;

        try
        {
            Api.Events.RaiseRunEnded();
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"RunEnded failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RoomManager), nameof(RoomManager.GenerateRooms))]
    [HarmonyPostfix]
    private static void AfterGenerateRooms()
    {
        try
        {
            Api.Events.RaiseFloorChanged(GameManager.Floor);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"FloorChanged failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RoomManager), nameof(RoomManager.LoadRoom))]
    [HarmonyPostfix]
    private static void AfterLoadRoom(RoomData? room)
    {
        if (room is null)
            return;

        try
        {
            Api.Events.RaiseRoomEntered(room);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"RoomEntered failed: {e.Message}");
        }
    }

    [HarmonyPatch(typeof(RoomManager), nameof(RoomManager.MarkRoomCleared))]
    [HarmonyPostfix]
    private static void AfterMarkRoomCleared(RoomManager __instance)
    {
        RoomData? room = __instance.currentRoom;
        if (room is null)
            return;

        try
        {
            Api.Events.RaiseRoomCleared(room);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"RoomCleared failed: {e.Message}");
        }
    }
}
