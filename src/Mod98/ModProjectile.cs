using System;
using System.Collections.Generic;

using DesktopSurvivors.Behaviors;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.Projectile;
using DesktopSurvivors.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

public abstract class ModProjectile : Projectile
{
    private const int CursorCell = 36;

    private static readonly Dictionary<Type, Texture2D?> Textures = new();

    private static readonly object TexturesLock = new();

    public virtual string Texture => ModItemRegistry.DefaultTexturePath(GetType());

    protected virtual int FrameWidth => 32;

    protected virtual int FrameHeight => 32;

    protected virtual int FrameCount => 1;

    protected virtual int FramesPerSecond => 8;

    protected sealed override GameBehavior CreateProjectileSprite()
    {
        int frameWidth = FrameWidth;
        int frameHeight = FrameHeight;
        int frameCount = FrameCount;

        if (frameWidth <= 0 || frameHeight <= 0 || frameCount <= 0)
        {
            Mod98Plugin.LogError(
                $"{GetType().FullName}: frame size {frameWidth}x{frameHeight} with {frameCount} frames is invalid, using the cursor sprite");
            return CreateFallbackSprite();
        }

        Texture2D? texture = GetTexture();

        if (texture is null)
            return CreateFallbackSprite();

        var sprite = new AnimatedSprite(GameObject, SpriteID.Spr_Weapon_Cursor)
        {
            Texture = texture,
            RenderLayer = ProjectileRenderLayer,
            Origin = new Vector2(frameWidth / 2f, frameHeight / 2f),
        };

        for (int frame = 0; frame < frameCount; frame++)
            sprite.AddFrame(frame * frameWidth, 0, frameWidth, frameHeight);

        sprite.SetFramesPerSecond(Math.Max(1, FramesPerSecond));
        return sprite;
    }

    private Texture2D? GetTexture()
    {
        Type type = GetType();

        lock (TexturesLock)
        {
            if (Textures.TryGetValue(type, out Texture2D? cached))
                return cached;

            string path = Api.EnsureExtension(Texture, ".png");
            Texture2D? texture;

            if (!Api.AssetExists(type.Assembly, path))
            {
                Mod98Plugin.LogError(
                    $"{nameof(ModProjectile)}: texture not found: '{path}' next to '{type.Assembly.GetName().Name}', using the cursor sprite");
                texture = null;
            }
            else
            {
                texture = Api.LoadTexture(type.Assembly, path);
            }

            Textures[type] = texture;
            return texture;
        }
    }

    private GameBehavior CreateFallbackSprite()
    {
        var sprite = new AnimatedSprite(GameObject, SpriteID.Spr_Weapon_Cursor)
        {
            RenderLayer = ProjectileRenderLayer,
            Origin = new Vector2(CursorCell / 2f, CursorCell / 2f),
        };

        sprite.AddFrame(0, 0, CursorCell, CursorCell);
        return sprite;
    }
}
