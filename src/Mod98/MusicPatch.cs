using System;
using System.IO;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Core;
using HarmonyLib;

namespace Mod98;

/// <summary>Redirects <see cref="TrackPlayer.Load"/> to a registered OGG for the current zone.</summary>
[HarmonyPatch(typeof(TrackPlayer), nameof(TrackPlayer.Load))]
internal static class MusicPatch
{
    [HarmonyPrefix]
    private static void Prefix(ref string path)
    {
        try
        {
            if (!MusicRegistry.TryResolve(path, GameManager.currentZone, out string replacement))
                return;

            if (string.Equals(path, replacement, StringComparison.Ordinal))
                return;

            Mod98Plugin.LogInfo($"music: zone {(int)GameManager.currentZone} uses '{Path.GetFileName(replacement)}'");
            path = replacement;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"music redirection failed: {e.Message}");
        }
    }
}
