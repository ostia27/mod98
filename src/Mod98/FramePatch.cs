using System;
using System.Reflection;
using DesktopSurvivors.Core;
using DesktopSurvivors.Managers;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>
/// Per-update hook: the game overrides <c>Game.Update</c>, so the seam is the non-virtual <c>Game.DoUpdate</c>.
/// </summary>
[HarmonyPatch]
internal static class FramePatch
{
    private const int FramesPerLog = 300;

    private static int frameCount;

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

            int frames = ++frameCount;
            if (frames % FramesPerLog == 0)
                Mod98Plugin.LogInfo(
                    $"frames={frames} game={SurvivorGame.Instance != null} state={GameManager.RoundRunning}");
        }
        catch (Exception)
        {
        }
    }
}
