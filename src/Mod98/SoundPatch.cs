using System;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework.Audio;

namespace Mod98;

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
        }

        return true;
    }
}
