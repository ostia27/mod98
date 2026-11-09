using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

using DesktopSurvivors.Behaviors;
using DesktopSurvivors.Behaviors.Graphics;
using DesktopSurvivors.Behaviors.Projectile;
using DesktopSurvivors.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>
/// Base class for a projectile with a mod texture and a horizontal sprite strip.
/// The texture is loaded and cached on the first spawn, so nothing touches the disk during <c>Load()</c>.
/// </summary>
public abstract class ModProjectile : Projectile
{
    /// <summary>Edge of one cell in <see cref="SpriteID.Spr_Weapon_Cursor"/>, the placeholder and fallback sprite.</summary>
    private const int CursorCell = 36;

    private static readonly Dictionary<Type, Texture2D?> Textures = new();

    private static readonly object TexturesLock = new();

    /// <summary>
    /// Texture file relative to the mod DLL, by default <c>&lt;namespace with slashes&gt;/&lt;class name&gt;.png</c>.
    /// A path without an extension gets <c>.png</c> appended.
    /// </summary>
    public virtual string Texture
    {
        get
        {
            Type type = GetType();
            string name = type.Name;
            string path = string.IsNullOrEmpty(type.Namespace) ? name : type.Namespace.Replace('.', '/') + "/" + name;

            return Path.HasExtension(path) ? path : path + ".png";
        }
    }

    /// <summary>Width of one animation frame in pixels.</summary>
    protected virtual int FrameWidth => 32;

    /// <summary>Height of one animation frame in pixels.</summary>
    protected virtual int FrameHeight => 32;

    /// <summary>Number of frames in the horizontal texture strip.</summary>
    protected virtual int FrameCount => 1;

    /// <summary>Animation speed.</summary>
    protected virtual int FramesPerSecond => 8;

    /// <summary>
    /// Builds the renderable once per pooled instance: the mod texture on an <see cref="AnimatedSprite"/>
    /// with frames laid out left to right, origin in the frame centre and the projectile render layer.
    /// A missing texture falls back to the cursor sprite with a single frame.
    /// </summary>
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

    /// <summary>Loads the texture once per concrete type; failures are cached so the log is written once.</summary>
    private Texture2D? GetTexture()
    {
        Type type = GetType();

        lock (TexturesLock)
        {
            if (Textures.TryGetValue(type, out Texture2D? cached))
                return cached;

            string texturePath = Texture;
            string path = Path.HasExtension(texturePath) ? texturePath : texturePath + ".png";
            Texture2D? texture;

            if (!FileExists(type.Assembly, path))
            {
                Mod98Plugin.LogError(
                    $"{nameof(ModProjectile)}: texture not found: '{path}' next to '{type.Assembly.GetName().Name}', using the cursor sprite");
                texture = null;
            }
            else
            {
                // Api.LoadTexture logs its own error when the file is unreadable or the device is not ready.
                texture = Api.LoadTexture(type.Assembly, path);
            }

            Textures[type] = texture;
            return texture;
        }
    }

    /// <summary>Cursor sprite with a single frame, used when the mod texture cannot be loaded.</summary>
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

    private static bool FileExists(Assembly owner, string relativePath)
    {
        try
        {
            string? directory = Path.GetDirectoryName(owner.Location);
            if (string.IsNullOrEmpty(directory))
                return false;

            return File.Exists(Path.GetFullPath(Path.Combine(directory, relativePath)));
        }
        catch (Exception)
        {
            return false;
        }
    }
}
