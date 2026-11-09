using System;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>
/// Prefix on <see cref="ResourceManager.GetSprite"/>: serves a mod override by name, then the extended icon
/// atlas through the postfix.
/// </summary>
[HarmonyPatch(typeof(ResourceManager), nameof(ResourceManager.GetSprite))]
internal static class AssetPatch
{
    [HarmonyPrefix]
    private static bool Prefix(SpriteID id, ref Texture2D __result)
    {
        try
        {
            if (Api.TryGetSprite(id.ToString(), out Texture2D? texture) && texture != null)
            {
                __result = texture;
                return false;
            }
        }
        catch (Exception)
        {
            // Keep the vanilla sprite when a mod override throws.
        }

        return true;
    }

    [HarmonyPostfix]
    private static void Postfix(SpriteID id, ref Texture2D __result)
    {
        try
        {
            IconAtlas.OnSpriteResolved(id, ref __result);
        }
        catch (Exception)
        {
            // Keep the vanilla texture.
        }
    }
}
