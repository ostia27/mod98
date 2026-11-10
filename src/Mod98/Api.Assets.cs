using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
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
    /// <returns>True when the override is registered; false for an unknown name, a null texture or an internal error.</returns>
    public static bool RegisterSprite(string assetName, Texture2D texture)
    {
        try
        {
            if (string.IsNullOrEmpty(assetName))
            {
                LogError($"{nameof(RegisterSprite)}: assetName is empty");
                return false;
            }

            if (!Enum.TryParse(assetName, out SpriteID id) || !Enum.IsDefined(id))
            {
                LogError($"{nameof(RegisterSprite)}('{assetName}'): not a {nameof(SpriteID)} name, check the spelling");
                return false;
            }

            if (texture is null)
            {
                LogError($"{nameof(RegisterSprite)}('{assetName}'): texture is null");
                return false;
            }

            // The game looks the override up by id.ToString(), so a differently cased name is stored canonically.
            if (State.RegisterSprite(id.ToString(), texture))
                LogWarning($"sprite '{id}' already overridden by another mod; last writer wins");

            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterSprite)}('{assetName}') failed: {e}");
            return false;
        }
    }

    /// <summary>Typed form of <see cref="RegisterSprite(string, Texture2D)"/>.</summary>
    /// <returns>True when the override is registered; false for a null texture or an internal error.</returns>
    public static bool RegisterSprite(SpriteID id, Texture2D texture) => RegisterSprite(id.ToString(), texture);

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
    /// <returns>True when the override is registered; false for an unknown name, a null sound or an internal error.</returns>
    public static bool RegisterSound(string assetName, SoundEffect sound)
    {
        try
        {
            if (string.IsNullOrEmpty(assetName))
            {
                LogError($"{nameof(RegisterSound)}: assetName is empty");
                return false;
            }

            if (!Enum.TryParse(assetName, out SoundID id) || !Enum.IsDefined(id))
            {
                LogError($"{nameof(RegisterSound)}('{assetName}'): not a {nameof(SoundID)} name, check the spelling");
                return false;
            }

            if (sound is null)
            {
                LogError($"{nameof(RegisterSound)}('{assetName}'): sound is null");
                return false;
            }

            // The game looks the override up by id.ToString(), so a differently cased name is stored canonically.
            if (State.RegisterSound(id.ToString(), sound))
                LogWarning($"sound '{id}' already overridden by another mod; last writer wins");

            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterSound)}('{assetName}') failed: {e}");
            return false;
        }
    }

    /// <summary>
    /// Typed form of <see cref="RegisterSound(string, SoundEffect)"/>.
    /// Also accepts an id returned by <see cref="ReserveSoundId"/>, which is stored under its numeric string
    /// so <see cref="SoundPatch"/> resolves it like a vanilla sound.
    /// </summary>
    /// <returns>True when the override is registered; false for an unreserved custom id, a null sound or an internal error.</returns>
    public static bool RegisterSound(SoundID id, SoundEffect sound)
    {
        try
        {
            if (sound is null)
            {
                LogError($"{nameof(RegisterSound)}('{id}'): sound is null");
                return false;
            }

            if (Enum.IsDefined(id))
                return RegisterSound(id.ToString(), sound);

            if (!State.IsReservedSoundId(id))
            {
                LogError($"{nameof(RegisterSound)}('{id}'): not a {nameof(SoundID)} name and no custom id was reserved");
                return false;
            }

            // SoundPatch looks the override up by id.ToString(); for a custom id that is its decimal number.
            string key = ((int)id).ToString(CultureInfo.InvariantCulture);

            if (State.RegisterSound(key, sound))
                LogWarning($"sound '{key}' already overridden by another mod; last writer wins");

            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterSound)}('{id}') failed: {e}");
            return false;
        }
    }

    /// <summary>Loads a WAV file next to the calling mod's DLL and registers it as a custom sound.</summary>
    /// <param name="relativePath">Path relative to the mod DLL; <c>.wav</c> is appended when no extension is given.</param>
    /// <returns>
    /// The custom <see cref="SoundID"/> to pass to <c>SoundPlayer.PlaySound</c>, or <c>(SoundID)(-1)</c> if the
    /// file cannot be loaded or registered.
    /// </returns>
    [MethodImpl(MethodImplOptions.NoInlining)] // otherwise GetCallingAssembly resolves to this assembly
    public static SoundID RegisterSound(string relativePath) =>
        RegisterSound(Assembly.GetCallingAssembly(), relativePath);

    /// <summary>Loads a sound relative to an explicit mod assembly and registers it as a custom sound.</summary>
    /// <param name="owner">Assembly whose directory holds the file; pass a helper's assembly from another DLL.</param>
    /// <param name="relativePath">Path relative to the mod DLL; <c>.wav</c> is appended when no extension is given.</param>
    /// <returns>
    /// The custom <see cref="SoundID"/> to pass to <c>SoundPlayer.PlaySound</c>, or <c>(SoundID)(-1)</c> if the
    /// file cannot be loaded or registered.
    /// </returns>
    public static SoundID RegisterSound(Assembly owner, string relativePath)
    {
        try
        {
            if (owner is null)
            {
                LogError($"{nameof(RegisterSound)}: owner assembly is null");
                return (SoundID)(-1);
            }

            if (string.IsNullOrWhiteSpace(relativePath))
            {
                LogError($"{nameof(RegisterSound)}: relativePath is empty");
                return (SoundID)(-1);
            }

            string path = Path.HasExtension(relativePath) ? relativePath : relativePath + ".wav";

            SoundEffect? sound = LoadSound(owner, path);
            if (sound is null)
                return (SoundID)(-1);

            SoundID id = ReserveSoundId();
            if ((int)id < 0)
            {
                LogError($"{nameof(RegisterSound)}('{relativePath}'): no custom sound id left");
                return (SoundID)(-1);
            }

            // The bool overload stores the sound under the numeric id, which is what SoundPatch resolves.
            if (!RegisterSound(id, sound))
            {
                LogError($"{nameof(RegisterSound)}('{relativePath}'): registration was rejected");
                return (SoundID)(-1);
            }

            LogInfo($"custom sound '{path}' registered as id {(int)id}");
            return id;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterSound)}('{relativePath}') failed: {e}");
            return (SoundID)(-1);
        }
    }

    /// <summary>Reserves a custom <see cref="SoundID"/> at or above 10000 for a mod sound.</summary>
    /// <returns>
    /// The id to pass to <see cref="RegisterSound(SoundID, SoundEffect)"/>;
    /// <c>(SoundID)(-1)</c> when the custom range is exhausted.
    /// </returns>
    public static SoundID ReserveSoundId()
    {
        try
        {
            SoundID id = State.ReserveSoundId();
            LogInfo($"custom sound id {(int)id} reserved");
            return id;
        }
        catch (Exception e)
        {
            LogError($"{nameof(ReserveSoundId)} failed: {e.Message}");
            return (SoundID)(-1);
        }
    }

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

    /// <summary>
    /// True when an optional file exists next to the mod DLL. Unlike <c>ResolveAssetPath</c> this never logs, so a
    /// missing optional asset is not reported as an error.
    /// </summary>
    internal static bool AssetExists(Assembly owner, string relativePath)
    {
        try
        {
            if (owner is null || string.IsNullOrWhiteSpace(relativePath))
                return false;

            string? modDirectory = Path.GetDirectoryName(owner.Location);
            if (string.IsNullOrEmpty(modDirectory))
                return false;

            return File.Exists(Path.GetFullPath(Path.Combine(modDirectory, relativePath)));
        }
        catch (Exception)
        {
            return false;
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
    public static int RegisterWeaponIcon(Color[] pixels) =>
        RegisterWeaponIcon(pixels, IconAtlas.WeaponCell, IconAtlas.WeaponCell);

    /// <summary>Registers a weapon icon of <paramref name="width"/>x<paramref name="height"/> pixels; anything but 36x36 is rejected.</summary>
    /// <returns>The value to return from <c>Weapon.SpriteIndex</c>, or -1 if the icon was rejected.</returns>
    public static int RegisterWeaponIcon(Color[] pixels, int width, int height) =>
        RegisterIcon(SpriteID.Spr_UI_WeaponIcons, pixels, width, height, IconAtlas.WeaponCell);

    /// <summary>Registers a 32x32 passive icon.</summary>
    /// <returns>The value to return from <c>PassiveItem.SpriteIndex</c>, or -1 if the icon was rejected.</returns>
    public static int RegisterPassiveIcon(Color[] pixels) =>
        RegisterPassiveIcon(pixels, IconAtlas.PassiveCell, IconAtlas.PassiveCell);

    /// <summary>Registers a passive icon of <paramref name="width"/>x<paramref name="height"/> pixels; anything but 32x32 is rejected.</summary>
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
