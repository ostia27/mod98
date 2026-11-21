using System;
using System.Reflection;
using HarmonyLib;
using Microsoft.Xna.Framework;

namespace Mod98;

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
        }
    }
}
