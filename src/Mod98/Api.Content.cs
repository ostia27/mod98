using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

using BepInEx;
using BepInEx.NET.Common;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors98.Shared.Items;

namespace Mod98;

public static partial class Api
{
    /// <summary>Adds a <see cref="Weapon"/> type to the random weapon pool and to the shared item list.</summary>
    /// <returns>false if the type is null, is not a <see cref="Weapon"/>, or is already registered.</returns>
    public static bool RegisterWeapon(Type weaponType) =>
        RegisterContent(nameof(RegisterWeapon), "weapon", weaponType, typeof(Weapon), State.RegisterWeapon);

    /// <summary>Generic form of <see cref="RegisterWeapon(Type)"/>; <typeparamref name="T"/> must be creatable by the game.</summary>
    public static bool RegisterWeapon<T>() where T : Weapon, new() => RegisterWeapon(typeof(T));

    /// <summary>Adds a <see cref="PassiveItem"/> type to the random passive pool and to the shared item list.</summary>
    /// <returns>false if the type is null, is not a <see cref="PassiveItem"/>, or is already registered.</returns>
    public static bool RegisterPassive(Type passiveType) =>
        RegisterContent(nameof(RegisterPassive), "passive", passiveType, typeof(PassiveItem), State.RegisterPassive);

    /// <summary>Generic form of <see cref="RegisterPassive(Type)"/>; <typeparamref name="T"/> must be creatable by the game.</summary>
    public static bool RegisterPassive<T>() where T : PassiveItem, new() => RegisterPassive(typeof(T));

    /// <summary>Adds an <see cref="ItemDrop"/> type to the drop lookup.</summary>
    /// <returns>false if the type is null, is not an <see cref="ItemDrop"/>, or is already registered.</returns>
    public static bool RegisterItemDrop(Type itemDropType) =>
        RegisterContent(nameof(RegisterItemDrop), "item drop", itemDropType, typeof(ItemDrop), State.RegisterItemDrop);

    /// <summary>Generic form of <see cref="RegisterItemDrop(Type)"/>; <typeparamref name="T"/> must be creatable by the game.</summary>
    public static bool RegisterItemDrop<T>() where T : ItemDrop, new() => RegisterItemDrop(typeof(T));

    /// <summary>Resolves the <see cref="ItemIDs"/> of a weapon registered through <see cref="RegisterWeapon(Type)"/>.</summary>
    /// <param name="name">Weapon type name (for example <c>TestWeapon</c>), weapon title, or numeric item id.</param>
    /// <param name="id">Item id of the matching weapon; <c>default</c> when no registered weapon matches.</param>
    /// <returns><c>true</c> if a registered weapon matches; otherwise <c>false</c>.</returns>
    /// <remarks>Never throws; an unexpected failure is logged as an error.</remarks>
    public static bool TryGetWeaponItemId(string name, out ItemIDs id)
    {
        id = default;

        try
        {
            return State.TryGetWeaponItemId(name, out id);
        }
        catch (Exception e)
        {
            LogError($"{nameof(TryGetWeaponItemId)}('{name}') failed: {e}");
            return false;
        }
    }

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

            if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
            {
                LogError($"{caller}: '{type.FullName}' needs a public parameterless constructor");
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
}
