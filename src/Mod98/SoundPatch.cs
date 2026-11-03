using System;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework.Audio;

namespace Mod98;

/// <summary>
/// Sound counterpart of <see cref="AssetPatch"/>: the one place where the game turns
/// a <see cref="SoundID"/> into a <c>SoundEffect</c>. The prefix serves a mod override by name, otherwise vanilla.
/// </summary>
[HarmonyPatch(typeof(ResourceManager), nameof(ResourceManager.GetSound))]
internal static class SoundPatch
{
    [HarmonyPrefix]
    private static bool Prefix(SoundID id, ref SoundEffect __result)
    {
        try
        {
            if (Api.TryGetSound(id.ToString(), out SoundEffect? sound) && sound != null)
            {
                __result = sound;
                return false;
            }
        }
        catch (Exception)
        {
            // A failing mod must not break sound loading, so the vanilla sound is served.
        }

        return true;
    }
}
