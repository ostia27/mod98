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
    /// <remarks>A <see cref="ModWeapon"/> additionally gets an automatic item id and a weapon icon.</remarks>
    public static bool RegisterWeapon(Type weaponType)
    {
        if (weaponType is not null && typeof(ModWeapon).IsAssignableFrom(weaponType))
            return RegisterModWeapon(weaponType);

        return RegisterContent(nameof(RegisterWeapon), "weapon", weaponType, typeof(Weapon), State.RegisterWeapon);
    }

    /// <summary>
    /// Generic form of <see cref="RegisterWeapon(Type)"/>; <typeparamref name="T"/> must be creatable by the game.
    /// A <see cref="ModWeapon"/> needs no <c>ItemID</c>, icon or reserved id: the type is instantiated once to read
    /// <see cref="ModWeapon.Texture"/>, its 36x36 icon is appended to the weapon atlas, and the item id is derived
    /// from the assembly and type name.
    /// </summary>
    public static bool RegisterWeapon<T>() where T : Weapon, new() => RegisterWeapon(typeof(T));

    /// <summary>Registers a <see cref="ModWeapon"/>: icon and automatic id first, then the normal weapon registration.</summary>
    private static bool RegisterModWeapon(Type type)
    {
        try
        {
            if (State.IsWeaponRegistered(type) || ModItemRegistry.IsRegistered(type))
            {
                LogError($"{nameof(RegisterWeapon)}: weapon '{type.FullName}' is already registered");
                return false;
            }

            if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
            {
                LogError($"{nameof(RegisterWeapon)}: '{type.FullName}' needs a public parameterless constructor");
                return false;
            }

            if (Activator.CreateInstance(type) is not ModWeapon weapon)
            {
                LogError($"{nameof(RegisterWeapon)}: '{type.FullName}' could not be created as a {nameof(ModWeapon)}");
                return false;
            }

            // The icon comes first: without it the item would exist in the pool with an invalid SpriteIndex.
            if (!ModItemRegistry.RegisterWeapon(type, type.Assembly, weapon.Texture, weapon.LoreTitle, weapon.Lore))
                return false;

            // The existing path adds the type to the pool and tracks its ItemID, which now reads the registry.
            return RegisterContent(nameof(RegisterWeapon), "weapon", type, typeof(Weapon), State.RegisterWeapon);
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterWeapon)}: mod weapon '{type.FullName}' failed: {e}");
            return false;
        }
    }

    /// <summary>Adds a <see cref="PassiveItem"/> type to the random passive pool and to the shared item list.</summary>
    /// <returns>false if the type is null, is not a <see cref="PassiveItem"/>, or is already registered.</returns>
    /// <remarks>A <see cref="ModPassive"/> additionally gets an automatic item id and a 32x32 passive icon.</remarks>
    public static bool RegisterPassive(Type passiveType)
    {
        if (passiveType is not null && typeof(ModPassive).IsAssignableFrom(passiveType))
            return RegisterModPassive(passiveType);

        return RegisterContent(nameof(RegisterPassive), "passive", passiveType, typeof(PassiveItem), State.RegisterPassive);
    }

    /// <summary>
    /// Generic form of <see cref="RegisterPassive(Type)"/>; <typeparamref name="T"/> must be creatable by the game.
    /// A <see cref="ModPassive"/> needs no <c>ItemID</c>, icon or reserved id: the type is instantiated once to read
    /// <see cref="ModPassive.Texture"/>, its 32x32 icon is appended to the passive atlas, and the item id is derived
    /// from the assembly and type name.
    /// </summary>
    public static bool RegisterPassive<T>() where T : PassiveItem, new() => RegisterPassive(typeof(T));

    /// <summary>Registers a <see cref="ModPassive"/>: icon and automatic id first, then the normal passive registration.</summary>
    private static bool RegisterModPassive(Type type)
    {
        try
        {
            if (State.IsPassiveRegistered(type) || ModItemRegistry.IsRegistered(type))
            {
                LogError($"{nameof(RegisterPassive)}: passive '{type.FullName}' is already registered");
                return false;
            }

            if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
            {
                LogError($"{nameof(RegisterPassive)}: '{type.FullName}' needs a public parameterless constructor");
                return false;
            }

            if (Activator.CreateInstance(type) is not ModPassive passive)
            {
                LogError($"{nameof(RegisterPassive)}: '{type.FullName}' could not be created as a {nameof(ModPassive)}");
                return false;
            }

            if (string.IsNullOrEmpty(passive.Title))
                LogWarning($"{nameof(RegisterPassive)}: '{type.FullName}' has an empty Title, so every such passive shares one Discovery entry and two of them break the Discovery list at startup");

            // The icon comes first: without it the item would exist in the pool with an invalid SpriteIndex.
            if (!ModItemRegistry.RegisterPassive(type, type.Assembly, passive.Texture))
                return false;

            // The existing path adds the type to the pool and tracks its ItemID, which now reads the registry.
            return RegisterContent(nameof(RegisterPassive), "passive", type, typeof(PassiveItem), State.RegisterPassive);
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterPassive)}: mod passive '{type.FullName}' failed: {e}");
            return false;
        }
    }

    /// <summary>Adds an <see cref="ItemDrop"/> type to the drop lookup.</summary>
    /// <returns>false if the type is null, is not an <see cref="ItemDrop"/>, or is already registered.</returns>
    /// <remarks>A <see cref="ModItemDrop"/> additionally gets an automatic item id and a sprite for its Discovery entry.</remarks>
    public static bool RegisterItemDrop(Type itemDropType)
    {
        if (itemDropType is not null && typeof(ModItemDrop).IsAssignableFrom(itemDropType))
            return RegisterModItemDrop(itemDropType);

        return RegisterContent(nameof(RegisterItemDrop), "item drop", itemDropType, typeof(ItemDrop), State.RegisterItemDrop);
    }

    /// <summary>
    /// Generic form of <see cref="RegisterItemDrop(Type)"/>; <typeparamref name="T"/> must be creatable by the game.
    /// A <see cref="ModItemDrop"/> needs no <c>ItemDropType</c> or reserved id: the type is instantiated once to read
    /// <see cref="ModItemDrop.Texture"/>, its 32x32 icon is appended to the passive atlas, and the item id is derived
    /// from the assembly and type name.
    /// </summary>
    public static bool RegisterItemDrop<T>() where T : ItemDrop, new() => RegisterItemDrop(typeof(T));

    /// <summary>Registers a <see cref="ModItemDrop"/>: sprite and automatic id first, then the normal drop registration.</summary>
    private static bool RegisterModItemDrop(Type type)
    {
        try
        {
            if (State.IsItemDropRegistered(type) || ModItemRegistry.IsRegistered(type))
            {
                LogError($"{nameof(RegisterItemDrop)}: item drop '{type.FullName}' is already registered");
                return false;
            }

            if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
            {
                LogError($"{nameof(RegisterItemDrop)}: '{type.FullName}' needs a public parameterless constructor");
                return false;
            }

            if (Activator.CreateInstance(type) is not ModItemDrop drop)
            {
                LogError($"{nameof(RegisterItemDrop)}: '{type.FullName}' could not be created as a {nameof(ModItemDrop)}");
                return false;
            }

            if (string.IsNullOrEmpty(drop.ItemTitle))
                LogWarning($"{nameof(RegisterItemDrop)}: '{type.FullName}' has an empty ItemTitle, so every such drop shares one Discovery entry and two of them break the Discovery list at startup");

            if (!ModItemRegistry.RegisterItemDrop(type, type.Assembly, drop.Texture))
                return false;

            return RegisterContent(nameof(RegisterItemDrop), "item drop", type, typeof(ItemDrop), State.RegisterItemDrop);
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterItemDrop)}: mod item drop '{type.FullName}' failed: {e}");
            return false;
        }
    }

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
    /// <remarks>
    /// <see cref="EnemyDefinition.Texture"/> is read relative to the calling mod's assembly.
    /// A helper that lives in another DLL calls <see cref="RegisterEnemy(Assembly, EnemyDefinition)"/> instead.
    /// </remarks>
    [MethodImpl(MethodImplOptions.NoInlining)] // otherwise GetCallingAssembly resolves to this assembly
    public static bool RegisterEnemy(EnemyDefinition enemy) =>
        RegisterEnemy(Assembly.GetCallingAssembly(), enemy);

    /// <summary>Registers an enemy whose <see cref="EnemyDefinition.Texture"/> belongs to <paramref name="owner"/>.</summary>
    /// <param name="owner">Assembly whose directory holds the texture.</param>
    /// <param name="enemy">Definition to register.</param>
    /// <returns>false if the definition is null, incomplete, already registered, or registered after the monster atlas was built.</returns>
    public static bool RegisterEnemy(Assembly owner, EnemyDefinition enemy)
    {
        try
        {
            if (!EnemyRegistry.TryRegister(enemy, owner, out string error))
            {
                LogError($"{nameof(RegisterEnemy)}: {error}");
                return false;
            }

            LogInfo($"enemy '{enemy.Id}' registered as EnemyTypes {(int)enemy.EnemyType}");

            if (enemy.Pixels is null)
                LogWarning($"enemy '{enemy.Id}': no sprite given, every frame shows vanilla cell 0");
            else if (!string.IsNullOrWhiteSpace(enemy.Texture))
                LogInfo($"enemy '{enemy.Id}': texture '{enemy.Texture}' loaded, {enemy.Width}x{enemy.Height}");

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
