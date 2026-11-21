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
    public static bool RegisterSprite(string assetName, Texture2D texture) =>
        RegisterNamedAsset<SpriteID, Texture2D>(
            nameof(RegisterSprite), "sprite", "texture", assetName, texture, State.RegisterSprite);

    public static bool RegisterSprite(SpriteID id, Texture2D texture) => RegisterSprite(id.ToString(), texture);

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

    public static bool TryGetSprite(SpriteID id, [NotNullWhen(true)] out Texture2D? texture) =>
        TryGetSprite(id.ToString(), out texture);

    public static bool RegisterSound(string assetName, SoundEffect sound) =>
        RegisterNamedAsset<SoundID, SoundEffect>(
            nameof(RegisterSound), "sound", "sound", assetName, sound, State.RegisterSound);

    private static bool RegisterNamedAsset<TEnum, TAsset>(
        string caller,
        string kind,
        string paramName,
        string assetName,
        TAsset asset,
        Func<string, TAsset, bool> register)
        where TEnum : struct, Enum
        where TAsset : class
    {
        try
        {
            if (string.IsNullOrEmpty(assetName))
            {
                LogError($"{caller}: assetName is empty");
                return false;
            }

            if (!Enum.TryParse(assetName, out TEnum id) || !Enum.IsDefined(id))
            {
                LogError($"{caller}('{assetName}'): not a {typeof(TEnum).Name} name, check the spelling");
                return false;
            }

            if (asset is null)
            {
                LogError($"{caller}('{assetName}'): {paramName} is null");
                return false;
            }

            if (register(id.ToString(), asset))
                LogWarning($"{kind} '{id}' already overridden by another mod; last writer wins");

            return true;
        }
        catch (Exception e)
        {
            LogError($"{caller}('{assetName}') failed: {e}");
            return false;
        }
    }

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

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static SoundID RegisterSound(string relativePath) =>
        RegisterSound(Assembly.GetCallingAssembly(), relativePath);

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

            string path = EnsureExtension(relativePath, ".wav");

            SoundEffect? sound = LoadSound(owner, path);
            if (sound is null)
                return (SoundID)(-1);

            SoundID id = ReserveSoundId();
            if ((int)id < 0)
            {
                LogError($"{nameof(RegisterSound)}('{relativePath}'): no custom sound id left");
                return (SoundID)(-1);
            }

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

    public static bool TryGetSound(SoundID id, [NotNullWhen(true)] out SoundEffect? sound) =>
        TryGetSound(id.ToString(), out sound);

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static Texture2D? LoadTexture(string relativePath) =>
        LoadTexture(Assembly.GetCallingAssembly(), relativePath);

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

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static SoundEffect? LoadSound(string relativePath) =>
        LoadSound(Assembly.GetCallingAssembly(), relativePath);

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

    internal static string EnsureExtension(string relativePath, string extension) =>
        Path.HasExtension(relativePath) ? relativePath : relativePath + extension;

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

    public static int RegisterWeaponIcon(Color[] pixels) =>
        RegisterWeaponIcon(pixels, IconAtlas.WeaponCell, IconAtlas.WeaponCell);

    public static int RegisterWeaponIcon(Color[] pixels, int width, int height) =>
        RegisterIcon(SpriteID.Spr_UI_WeaponIcons, pixels, width, height, IconAtlas.WeaponCell);

    public static int RegisterPassiveIcon(Color[] pixels) =>
        RegisterPassiveIcon(pixels, IconAtlas.PassiveCell, IconAtlas.PassiveCell);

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
