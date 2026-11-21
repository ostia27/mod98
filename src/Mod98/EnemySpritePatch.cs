using System;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.UI;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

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

            Texture2D? texture = ResourceManager.GetSprite(atlas);
            if (texture is null)
                return true;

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

            __instance.spriteID = atlas;
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }
}
