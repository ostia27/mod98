using System;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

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
        }
    }
}
