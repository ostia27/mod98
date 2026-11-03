using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.NET.Common;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Behaviors.Injections;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>Public entry point for mods: content registration, asset overrides, events, game state.</summary>
/// <remarks>Nothing throws on bad input: failures are logged and reported as <c>false</c> or <c>-1</c>.</remarks>
public static class Api
{
    /// <summary>API version, also reported to BepInEx in <see cref="BepInPlugin"/>.</summary>
    public const string Version = "0.8.0";

    private static ApiState State => ApiState.Instance;

    private static string? dataDirectory;

    // ------------------------------------------------------------------ game state

    /// <summary>Events the game publishes to mods; subscribe at any time.</summary>
    public static Events Events { get; } = new Events();

    /// <summary>Current player, or null outside a run.</summary>
    public static Player? Player => TryGetPlayer(out Player? player) ? player : null;

    /// <summary>Reads the current player without conflating "no run" with "the game threw".</summary>
    public static bool TryGetPlayer([NotNullWhen(true)] out Player? player)
    {
        try
        {
            player = GameManager.Player;
            return player is not null;
        }
        catch (Exception e)
        {
            LogError($"{nameof(TryGetPlayer)}: {e.Message}");
            player = null;
            return false;
        }
    }

    /// <summary>True while a round is running.</summary>
    public static bool IsRoundRunning
    {
        get
        {
            try
            {
                return GameManager.RoundRunning;
            }
            catch (Exception e)
            {
                LogError($"{nameof(IsRoundRunning)}: {e.Message}");
                return false;
            }
        }
    }

    /// <summary>True if BepInEx loaded a plugin with this GUID.</summary>
    public static bool IsModLoaded(string guid)
    {
        try
        {
            return !string.IsNullOrEmpty(guid) && NetChainloader.Instance?.Plugins.ContainsKey(guid) == true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(IsModLoaded)}('{guid}') failed: {e}");
            return false;
        }
    }

    // ------------------------------------------------------------------ run state

    /// <summary>Current health of the player, 0 outside a run.</summary>
    public static float Health
    {
        get
        {
            try
            {
                return GameManager.Player is null ? 0f : GameManager.GetPlayerHealth();
            }
            catch (Exception e)
            {
                LogError($"{nameof(Health)}: {e.Message}");
                return 0f;
            }
        }
    }

    /// <summary>Maximum health of the player, 0 outside a run.</summary>
    public static float MaxHealth
    {
        get
        {
            try
            {
                return GameManager.Player is null ? 0f : GameManager.GetPlayerStats().GetMaxHealth();
            }
            catch (Exception e)
            {
                LogError($"{nameof(MaxHealth)}: {e.Message}");
                return 0f;
            }
        }
    }

    /// <summary>Heals the player through <c>GameManager.AddHealth</c>, so the game clamps at the maximum and reports the change.</summary>
    public static void Heal(float amount)
    {
        try
        {
            if (GameManager.Player is null)
            {
                LogError($"{nameof(Heal)}: no run is running");
                return;
            }

            GameManager.AddHealth(amount);
        }
        catch (Exception e)
        {
            LogError($"{nameof(Heal)}({amount}) failed: {e}");
        }
    }

    /// <summary>Damages the player through <c>GameManager.LoseHealth</c>, so the game keeps its death handling.</summary>
    public static void Damage(float amount)
    {
        try
        {
            if (GameManager.Player is null)
            {
                LogError($"{nameof(Damage)}: no run is running");
                return;
            }

            GameManager.LoseHealth(amount);
        }
        catch (Exception e)
        {
            LogError($"{nameof(Damage)}({amount}) failed: {e}");
        }
    }

    /// <summary>Currency the player holds, rounded to the nearest unit.</summary>
    public static int Currency
    {
        get
        {
            try
            {
                return (int)MathF.Round(GameManager.GetCurrency());
            }
            catch (Exception e)
            {
                LogError($"{nameof(Currency)}: {e.Message}");
                return 0;
            }
        }
    }

    /// <summary>Adds currency through <c>GameManager.AddCurrency</c>, which also counts the run income and refreshes the HUD.</summary>
    public static void AddCurrency(int amount)
    {
        try
        {
            GameManager.AddCurrency(amount);
        }
        catch (Exception e)
        {
            LogError($"{nameof(AddCurrency)}({amount}) failed: {e}");
        }
    }

    // ------------------------------------------------------------------ data

    /// <summary>Folder under the game's app data that mods can write to, created on first access.</summary>
    public static string DataDirectory
    {
        get
        {
            if (dataDirectory is not null)
                return dataDirectory;

            try
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Desktop Survivors 98",
                    "Modding");
                Directory.CreateDirectory(path);
                dataDirectory = path;
                return path;
            }
            catch (Exception e)
            {
                LogError($"{nameof(DataDirectory)} failed: {e}");
                return "";
            }
        }
    }

    // ------------------------------------------------------------------ assets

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

    /// <summary>Loads a texture from a file next to the calling mod's DLL.</summary>
    /// <returns>The texture, or null if the file is missing or the game has no GraphicsDevice yet.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)] // otherwise GetCallingAssembly resolves to this assembly
    public static Texture2D? LoadTexture(string relativePath)
    {
        try
        {
            Assembly modAssembly = Assembly.GetCallingAssembly();
            string? path = ResolveAssetPath(modAssembly, relativePath, nameof(LoadTexture));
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
    public static SoundEffect? LoadSound(string relativePath)
    {
        try
        {
            Assembly modAssembly = Assembly.GetCallingAssembly();
            string? path = ResolveAssetPath(modAssembly, relativePath, nameof(LoadSound));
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

    // ------------------------------------------------------------------ icons

    /// <summary>Registers a 36x36 weapon icon.</summary>
    /// <returns>The value to return from <c>Weapon.SpriteIndex</c>, or -1 if the icon was rejected.</returns>
    public static int RegisterWeaponIcon(Color[] pixels, int width, int height) =>
        RegisterIcon(SpriteID.Spr_UI_WeaponIcons, pixels, width, height);

    /// <summary>Registers a 32x32 passive icon.</summary>
    /// <returns>The value to return from <c>PassiveItem.SpriteIndex</c>, or -1 if the icon was rejected.</returns>
    public static int RegisterPassiveIcon(Color[] pixels, int width, int height) =>
        RegisterIcon(SpriteID.Spr_UI_PassiveIcons, pixels, width, height);

    private static int RegisterIcon(SpriteID atlas, Color[] pixels, int width, int height)
    {
        try
        {
            if (pixels is null)
            {
                LogError($"{atlas} icon: pixels are null");
                return -1;
            }

            if (width <= 0 || height <= 0)
            {
                LogError($"{atlas} icon: bad size {width}x{height}");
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

    // ------------------------------------------------------------------ content

    /// <summary>Adds a <see cref="Weapon"/> type to the random weapon pool and to the shared item list.</summary>
    /// <returns>false if the type is null, is not a <see cref="Weapon"/>, or is already registered.</returns>
    public static bool RegisterWeapon(Type weaponType) =>
        RegisterContent(nameof(RegisterWeapon), "weapon", weaponType, typeof(Weapon), State.RegisterWeapon);

    /// <summary>Adds a <see cref="PassiveItem"/> type to the random passive pool and to the shared item list.</summary>
    /// <returns>false if the type is null, is not a <see cref="PassiveItem"/>, or is already registered.</returns>
    public static bool RegisterPassive(Type passiveType) =>
        RegisterContent(nameof(RegisterPassive), "passive", passiveType, typeof(PassiveItem), State.RegisterPassive);

    /// <summary>Adds an <see cref="ItemDrop"/> type to the drop lookup.</summary>
    /// <returns>false if the type is null, is not an <see cref="ItemDrop"/>, or is already registered.</returns>
    public static bool RegisterItemDrop(Type itemDropType) =>
        RegisterContent(nameof(RegisterItemDrop), "item drop", itemDropType, typeof(ItemDrop), State.RegisterItemDrop);

    private static bool RegisterContent(string caller, string kind, Type? type, Type baseType, Func<Type, bool> register)
    {
        try
        {
            if (type is null)
            {
                LogError($"{caller}: type is null");
                return false;
            }

            if (!baseType.IsAssignableFrom(type))
            {
                LogError($"{caller}: '{type.FullName}' is not a {baseType.Name}");
                return false;
            }

            if (!register(type))
            {
                LogError($"{caller}: {kind} '{type.FullName}' is already registered");
                return false;
            }

            LogInfo($"{kind} registered: {type.FullName}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{caller}: {kind} '{type?.FullName}' failed: {e}");
            return false;
        }
    }

    // ------------------------------------------------------------------ zones

    /// <summary>Adds a dungeon zone to the game's zone table so it can be started with <c>GameManager.LoadAndBeginZone</c>.</summary>
    /// <returns>false if the definition is null, incomplete, already registered, or uses a value the game cannot handle.</returns>
    public static bool RegisterZone(ZoneDefinition zone)
    {
        try
        {
            if (!ZoneRegistry.TryRegister(zone, out string error))
            {
                LogError($"{nameof(RegisterZone)}: {error}");
                return false;
            }

            LogInfo($"zone '{zone.Id}' registered as ZoneIDs {(int)zone.ZoneID}, art from {zone.ArtZone}");
            LogWarning($"zone '{zone.Id}': rooms come from the vanilla generator, only their shop and chance types can be chosen with {nameof(RegisterRoom)}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterZone)}('{zone?.Id}') failed: {e}");
            return false;
        }
    }

    /// <summary>Adds a room type to the pool the generator draws the shop and chance rooms of a mod zone from.</summary>
    /// <returns>false if the definition is null, incomplete, already registered, names a zone that is not registered, or uses a room type the generator cannot place.</returns>
    public static bool RegisterRoom(RoomDefinition room)
    {
        try
        {
            if (!RoomRegistry.TryRegister(room, out string error))
            {
                LogError($"{nameof(RegisterRoom)}: {error}");
                return false;
            }

            LogInfo($"room '{room.Id}' registered for zone '{room.ZoneId}' as {room.Type}, weight {room.Weight}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterRoom)}('{room?.Id}') failed: {e}");
            return false;
        }
    }

    // ------------------------------------------------------------------ enemies

    /// <summary>Adds an enemy to the game's stat, behavior and sprite tables; the assigned id lands in <see cref="EnemyDefinition.EnemyType"/>.</summary>
    /// <returns>false if the definition is null, incomplete, already registered, or registered after the monster atlas was built.</returns>
    public static bool RegisterEnemy(EnemyDefinition enemy)
    {
        try
        {
            if (!EnemyRegistry.TryRegister(enemy, out string error))
            {
                LogError($"{nameof(RegisterEnemy)}: {error}");
                return false;
            }

            LogInfo($"enemy '{enemy.Id}' registered as EnemyTypes {(int)enemy.EnemyType}");

            if (enemy.Pixels is null)
                LogWarning($"enemy '{enemy.Id}': no sprite given, every frame shows vanilla cell 0");

            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterEnemy)}('{enemy?.Id}') failed: {e}");
            return false;
        }
    }

    // ------------------------------------------------------------------ waves

    /// <summary>Replaces the wave the game generates for a zone with the one registered here.</summary>
    /// <returns>false if the definition is null, incomplete, already registered, or names a zone that does not exist.</returns>
    public static bool RegisterWave(WaveDefinition wave)
    {
        try
        {
            if (!WaveRegistry.TryRegister(wave, out string error))
            {
                LogError($"{nameof(RegisterWave)}: {error}");
                return false;
            }

            LogInfo(string.IsNullOrWhiteSpace(wave.ZoneId)
                ? $"wave '{wave.Id}' registered for every zone"
                : $"wave '{wave.Id}' registered for zone '{wave.ZoneId}'");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterWave)}('{wave?.Id}') failed: {e}");
            return false;
        }
    }

    // ------------------------------------------------------------------ item ids

    /// <summary>Reserves a fresh item id from 9000 up for the calling mod and remembers the owner.</summary>
    /// <returns>The id to cast into <c>ItemID</c>, or -1 if the caller could not be resolved.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)] // otherwise StackFrame(1) is this method, not the caller
    public static int ReserveItemId()
    {
        Assembly? assembly = new StackFrame(1, false).GetMethod()?.DeclaringType?.Assembly;
        if (assembly is null)
        {
            LogError($"{nameof(ReserveItemId)}: cannot resolve the calling assembly");
            return -1;
        }

        return ReserveItemId(assembly);
    }

    /// <summary>Reserves an item id for an explicit assembly, for mods whose helper lives in another DLL.</summary>
    /// <returns>The id to cast into <c>ItemID</c>, or -1 on failure.</returns>
    public static int ReserveItemId(Assembly owner)
    {
        try
        {
            if (owner is null)
            {
                LogError($"{nameof(ReserveItemId)}: owner is null");
                return -1;
            }

            string mod = ModNameOf(owner);
            int id = State.ReserveItemId(mod);
            LogInfo($"item id {id} reserved for '{mod}'");
            return id;
        }
        catch (Exception e)
        {
            LogError($"{nameof(ReserveItemId)} failed: {e}");
            return -1;
        }
    }

    /// <summary>Mod name of an assembly: chainloader entry, else its <see cref="BepInPlugin"/> name, else the assembly name.</summary>
    private static string ModNameOf(Assembly assembly)
    {
        try
        {
            var plugins = NetChainloader.Instance?.Plugins;
            if (plugins is not null)
            {
                foreach (PluginInfo info in plugins.Values)
                    if (string.Equals(info.Location, assembly.Location, StringComparison.OrdinalIgnoreCase))
                        return info.Metadata.Name;
            }

            BepInPlugin[] attributes = MetadataHelper.GetAttributes<BepInPlugin>(assembly);
            if (attributes.Length > 0 && !string.IsNullOrEmpty(attributes[0].Name))
                return attributes[0].Name;
        }
        catch (Exception)
        {
            // Fall through to the assembly name.
        }

        return assembly.GetName().Name ?? "<unknown>";
    }

    // ------------------------------------------------------------------ effects

    /// <summary>Adds a <see cref="StatInjectionEffect"/> type to the pool an injection draws its stat effect from.</summary>
    /// <returns>false if the type is null, is not a <c>StatInjectionEffect</c>, is abstract, or is already registered.</returns>
    public static bool RegisterStatInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterStatInjection), effectType, EffectRegistry.InjectionSlot.Stat);

    /// <summary>Adds a <see cref="PositiveInjectionEffect"/> type to the pool an injection draws its bonus effect from.</summary>
    /// <returns>false if the type is null, is not a <c>PositiveInjectionEffect</c>, is abstract, or is already registered.</returns>
    public static bool RegisterPositiveInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterPositiveInjection), effectType, EffectRegistry.InjectionSlot.Positive);

    /// <summary>Adds a <see cref="NegativeInjectionEffect"/> type to the pool an injection draws its bonus effect from.</summary>
    /// <returns>false if the type is null, is not a <c>NegativeInjectionEffect</c>, is abstract, or is already registered.</returns>
    public static bool RegisterNegativeInjection(Type effectType) =>
        RegisterInjection(nameof(RegisterNegativeInjection), effectType, EffectRegistry.InjectionSlot.Negative);

    private static bool RegisterInjection(string caller, Type? effectType, EffectRegistry.InjectionSlot slot)
    {
        try
        {
            if (!EffectRegistry.TryRegisterInjection(effectType, slot, out string error))
            {
                LogError($"{caller}: {error}");
                return false;
            }

            LogInfo($"{slot.ToString().ToLowerInvariant()} injection registered: {effectType!.FullName}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{caller}: '{effectType?.FullName}' failed: {e}");
            return false;
        }
    }

    /// <summary>Adds a <c>ChanceEffect_Positive</c> or <c>ChanceEffect_Negative</c> type to the pool a chance room draws from.</summary>
    /// <returns>false if the type is null, is not of the matching base class, is abstract, is already registered, or the game has no effect list.</returns>
    public static bool RegisterChanceEffect(Type effectType, bool positive)
    {
        try
        {
            if (!EffectRegistry.TryRegisterChanceEffect(effectType, positive, out string error, out int poolSize))
            {
                if (error.Length > 0)
                    LogError($"{nameof(RegisterChanceEffect)}: {error}");

                return false;
            }

            LogInfo($"{(positive ? "positive" : "negative")} chance effect registered: {effectType.FullName}, pool size {poolSize}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterChanceEffect)}('{effectType?.FullName}') failed: {e}");
            return false;
        }
    }

    // ------------------------------------------------------------------ log

    private static void LogInfo(string message) => Mod98Plugin.LogInfo(message);

    private static void LogWarning(string message) => Mod98Plugin.LogWarning(message);

    private static void LogError(string message) => Mod98Plugin.LogError(message);
}
