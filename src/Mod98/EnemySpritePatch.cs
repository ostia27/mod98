using System;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>Builds the four monster frames of a mod enemy; vanilla ids keep the original sprite setup.</summary>
[HarmonyPatch(typeof(Enemy), "SetupSprite")]
internal static class EnemySpritePatch
{
    [HarmonyPrefix]
    private static bool Prefix(Enemy __instance)
    {
        if (!EnemyRegistry.TryGetSpriteIndex(__instance.EnemyType, out int spriteIndex))
            return true;

        try
        {
            AnimatedSprite? sprite = __instance.animatedSprite;
            if (sprite is null)
                return true;

            SpriteID atlas = SettingsMenu.checkbox_enemyOutlines?.state == true
                ? SpriteID.Spr_Monsters_Outlined
                : SpriteID.Spr_Monsters_Normal;

            // Resolve the atlas first: the first call builds it and only then knows where mod cells start.
            Texture2D? texture = ResourceManager.GetSprite(atlas);
            if (texture is null)
                return true;

            // No pixels registered: frame 0 of the vanilla atlas, as for the first vanilla enemy.
            int x = 0;
            int y = 0;
            if (spriteIndex >= 0)
                IconAtlas.TryGetEnemyFrame(atlas, spriteIndex, out x, out y);

            int cell = IconAtlas.MonsterCell;

            sprite.ClearFrames();
            sprite.Texture = texture;

            for (int frame = 0; frame < IconAtlas.MonsterFrames; frame++)
                sprite.AddFrame(x + frame * cell, y, cell, cell, trim: false);

            sprite.Origin = new Vector2(cell / 2f, cell / 2f);

            // HitFlash swaps the texture for the mask of this id and back.
            __instance.spriteID = atlas;
            return false;
        }
        catch (Exception)
        {
            // Fall back to the vanilla sprite setup.
            return true;
        }
    }
}
