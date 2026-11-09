using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

using DesktopSurvivors.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

public static partial class Api
{
    /// <summary>Replaces the vanilla sprite loaded for <paramref name="assetName"/> (a <see cref="SpriteID"/> name).</summary>
    public static void RegisterSprite(string assetName, Texture2D texture)
    {
        try
        {
            if (string.IsNullOrEmpty(assetName))
            {
                LogError($"{nameof(RegisterSprite)}: assetName is empty");
                return;
            }

            if (texture is null)
            {
                LogError($"{nameof(RegisterSprite)}('{assetName}'): texture is null");
                return;
            }

            if (State.RegisterSprite(assetName, texture))
                LogWarning($"sprite '{assetName}' already overridden by another mod; last writer wins");
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterSprite)}('{assetName}') failed: {e}");
        }
    }

    /// <summary>Typed form of <see cref="RegisterSprite(string, Texture2D)"/>.</summary>
    public static void RegisterSprite(SpriteID id, Texture2D texture) => RegisterSprite(id.ToString(), texture);

    /// <summary>The sprite registered by a mod for <paramref name="assetName"/>.</summary>
    public static bool TryGetSprite(string assetName, [NotNullWhen(true)] out Texture2D? texture)
    {
        try
        {
            if (!string.IsNullOrEmpty(assetName))
                return State.TryGetSprite(assetName, out texture);
        }
        catch (Exception e)
        {
            LogError($"{nameof(TryGetSprite)}('{assetName}') failed: {e}");
        }

        texture = null;
        return false;
    }

    /// <summary>Typed form of <see cref="TryGetSprite(string, out Texture2D?)"/>.</summary>
    public static bool TryGetSprite(SpriteID id, [NotNullWhen(true)] out Texture2D? texture) =>
        TryGetSprite(id.ToString(), out texture);

    /// <summary>Replaces the vanilla sound loaded for <paramref name="assetName"/> (a <see cref="SoundID"/> name).</summary>
    public static void RegisterSound(string assetName, SoundEffect sound)
    {
        try
        {
            if (string.IsNullOrEmpty(assetName))
            {
                LogError($"{nameof(RegisterSound)}: assetName is empty");
                return;
            }

            if (sound is null)
            {
                LogError($"{nameof(RegisterSound)}('{assetName}'): sound is null");
                return;
            }

            if (State.RegisterSound(assetName, sound))
                LogWarning($"sound '{assetName}' already overridden by another mod; last writer wins");
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterSound)}('{assetName}') failed: {e}");
        }
    }

    /// <summary>Typed form of <see cref="RegisterSound(string, SoundEffect)"/>.</summary>
    public static void RegisterSound(SoundID id, SoundEffect sound) => RegisterSound(id.ToString(), sound);

    /// <summary>The sound registered by a mod for <paramref name="assetName"/>.</summary>
    public static bool TryGetSound(string assetName, [NotNullWhen(true)] out SoundEffect? sound)
    {
        try
        {
            if (!string.IsNullOrEmpty(assetName))
                return State.TryGetSound(assetName, out sound);
        }
        catch (Exception e)
        {
            LogError($"{nameof(TryGetSound)}('{assetName}') failed: {e}");
        }

        sound = null;
        return false;
    }

    /// <summary>Typed form of <see cref="TryGetSound(string, out SoundEffect?)"/>.</summary>
    public static bool TryGetSound(SoundID id, [NotNullWhen(true)] out SoundEffect? sound) =>
        TryGetSound(id.ToString(), out sound);

    /// <summary>Loads a texture from a file next to the calling mod's DLL.</summary>
    /// <returns>The texture, or null if the file is missing or the game has no GraphicsDevice yet.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)] // otherwise GetCallingAssembly resolves to this assembly
    public static Texture2D? LoadTexture(string relativePath) =>
        LoadTexture(Assembly.GetCallingAssembly(), relativePath);

    /// <summary>Loads a texture relative to an explicit mod assembly, for helpers that live in another DLL.</summary>
    /// <returns>The texture, or null if the file is missing or the game has no GraphicsDevice yet.</returns>
    public static Texture2D? LoadTexture(Assembly owner, string relativePath)
    {
        try
        {
            string? path = ResolveAssetPath(owner, relativePath, nameof(LoadTexture));
            if (path is null)
                return null;

            if (SurvivorGame.Instance is null)
            {
                LogError($"{nameof(LoadTexture)}('{relativePath}'): the game has no GraphicsDevice yet");
                return null;
            }

            GraphicsDevice? device = SurvivorGame.GetGraphicsDevice();
            if (device is null)
            {
                LogError($"{nameof(LoadTexture)}('{relativePath}'): the game has no GraphicsDevice yet");
                return null;
            }

            using FileStream stream = File.OpenRead(path);
            return Texture2D.FromStream(device, stream);
        }
        catch (Exception e)
        {
            LogError($"{nameof(LoadTexture)}('{relativePath}') failed: {e}");
            return null;
        }
    }

    /// <summary>Loads a sound from a file next to the calling mod's DLL.</summary>
    /// <returns>The sound, or null if the file is missing or unreadable.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static SoundEffect? LoadSound(string relativePath) =>
        LoadSound(Assembly.GetCallingAssembly(), relativePath);

    /// <summary>Loads a sound relative to an explicit mod assembly, for helpers that live in another DLL.</summary>
    /// <returns>The sound, or null if the file is missing or unreadable.</returns>
    public static SoundEffect? LoadSound(Assembly owner, string relativePath)
    {
        try
        {
            string? path = ResolveAssetPath(owner, relativePath, nameof(LoadSound));
            if (path is null)
                return null;

            using FileStream stream = File.OpenRead(path);
            return SoundEffect.FromStream(stream);
        }
        catch (Exception e)
        {
            LogError($"{nameof(LoadSound)}('{relativePath}') failed: {e}");
            return null;
        }
    }

    private static string? ResolveAssetPath(Assembly modAssembly, string relativePath, string caller)
    {
        if (modAssembly is null)
        {
            LogError($"{caller}: owner assembly is null");
            return null;
        }

        if (string.IsNullOrWhiteSpace(relativePath))
        {
            LogError($"{caller}: relativePath is empty");
            return null;
        }

        string? modDirectory = Path.GetDirectoryName(modAssembly.Location);
        if (string.IsNullOrEmpty(modDirectory))
        {
            LogError($"{caller}('{relativePath}'): cannot locate the directory of '{modAssembly.GetName().Name}'");
            return null;
        }

        string fullPath = Path.GetFullPath(Path.Combine(modDirectory, relativePath));
        if (!File.Exists(fullPath))
        {
            LogError($"{caller}('{relativePath}'): file not found: {fullPath}");
            return null;
        }

        return fullPath;
    }

    /// <summary>Registers a 36x36 weapon icon.</summary>
    /// <returns>The value to return from <c>Weapon.SpriteIndex</c>, or -1 if the icon was rejected.</returns>
    public static int RegisterWeaponIcon(Color[] pixels, int width, int height) =>
        RegisterIcon(SpriteID.Spr_UI_WeaponIcons, pixels, width, height, IconAtlas.WeaponCell);

    /// <summary>Registers a 32x32 passive icon.</summary>
    /// <returns>The value to return from <c>PassiveItem.SpriteIndex</c>, or -1 if the icon was rejected.</returns>
    public static int RegisterPassiveIcon(Color[] pixels, int width, int height) =>
        RegisterIcon(SpriteID.Spr_UI_PassiveIcons, pixels, width, height, IconAtlas.PassiveCell);

    private static int RegisterIcon(SpriteID atlas, Color[] pixels, int width, int height, int cell)
    {
        try
        {
            if (pixels is null)
            {
                LogError($"{atlas} icon: pixels are null");
                return -1;
            }

            if (width != cell || height != cell)
            {
                LogError($"{atlas} icon: {width}x{height} given, {cell}x{cell} expected");
                return -1;
            }

            if (pixels.LongLength < (long)width * height)
            {
                LogError($"{atlas} icon: {pixels.LongLength} pixels given, {width}x{height} expected");
                return -1;
            }

            return IconAtlas.Register(atlas, pixels, width, height);
        }
        catch (Exception e)
        {
            LogError($"{atlas} icon registration failed: {e}");
            return -1;
        }
    }
}
