using System;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>
/// Per-update hook: the game overrides <c>Game.Update</c>, so the seam is the non-virtual <c>Game.DoUpdate</c>.
/// </summary>
[HarmonyPatch]
internal static class FramePatch
{
    private static bool gameReady;

    private static MethodBase TargetMethod() => AccessTools.Method(typeof(Game), "DoUpdate");

    private static void Prefix()
    {
        try
        {
            Api.Events.RaiseFrameUpdate();

            if (!gameReady)
            {
                gameReady = true;
                Api.Events.RaiseGameReady();
            }
        }
        catch (Exception)
        {
            // The frame hook must not break the game loop.
        }
    }
}
