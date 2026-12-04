using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

using BepInEx;
using BepInEx.NET.Common;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;

namespace Mod98;

public static partial class Api
{
    public static bool RegisterWeapon(Type weaponType)
    {
        if (weaponType is not null && typeof(ModWeapon).IsAssignableFrom(weaponType))
        {
            return RegisterModContent<ModWeapon>(
                nameof(RegisterWeapon),
                "weapon",
                weaponType,
                typeof(Weapon),
                State.IsWeaponRegistered,
                weapon => ModItemRegistry.RegisterWeapon(weaponType, weaponType.Assembly, weapon.Texture, weapon.LoreTitle, weapon.Lore),
                State.RegisterWeapon);
        }

        return RegisterContent(nameof(RegisterWeapon), "weapon", weaponType, typeof(Weapon), State.RegisterWeapon);
    }

    public static bool RegisterWeapon<T>() where T : Weapon, new() => RegisterWeapon(typeof(T));

    public static bool RegisterPassive(Type passiveType)
    {
        if (passiveType is not null && typeof(ModPassive).IsAssignableFrom(passiveType))
        {
            return RegisterModContent<ModPassive>(
                nameof(RegisterPassive),
                "passive",
                passiveType,
                typeof(PassiveItem),
                State.IsPassiveRegistered,
                passive =>
                {
                    if (string.IsNullOrEmpty(passive.Title))
                        LogWarning($"{nameof(RegisterPassive)}: '{passiveType.FullName}' has an empty Title, so every such passive shares one Discovery entry and two of them break the Discovery list at startup");

                    return ModItemRegistry.RegisterPassive(passiveType, passiveType.Assembly, passive.Texture);
                },
                State.RegisterPassive);
        }

        return RegisterContent(nameof(RegisterPassive), "passive", passiveType, typeof(PassiveItem), State.RegisterPassive);
    }

    public static bool RegisterPassive<T>() where T : PassiveItem, new() => RegisterPassive(typeof(T));

    public static bool RegisterItemDrop(Type itemDropType)
    {
        if (itemDropType is not null && typeof(ModItemDrop).IsAssignableFrom(itemDropType))
        {
            return RegisterModContent<ModItemDrop>(
                nameof(RegisterItemDrop),
                "item drop",
                itemDropType,
                typeof(ItemDrop),
                State.IsItemDropRegistered,
                drop =>
                {
                    if (string.IsNullOrEmpty(drop.ItemTitle))
                        LogWarning($"{nameof(RegisterItemDrop)}: '{itemDropType.FullName}' has an empty ItemTitle, so every such drop shares one Discovery entry and two of them break the Discovery list at startup");

                    return ModItemRegistry.RegisterItemDrop(itemDropType, itemDropType.Assembly, drop.Texture);
                },
                State.RegisterItemDrop);
        }

        return RegisterContent(nameof(RegisterItemDrop), "item drop", itemDropType, typeof(ItemDrop), State.RegisterItemDrop);
    }

    public static bool RegisterItemDrop<T>() where T : ItemDrop, new() => RegisterItemDrop(typeof(T));

    private static bool RegisterModContent<TMod>(
        string caller,
        string kind,
        Type type,
        Type baseType,
        Func<Type, bool> isRegistered,
        Func<TMod, bool> registerMeta,
        Func<Type, bool> register)
        where TMod : class
    {
        try
        {
            if (isRegistered(type) || ModItemRegistry.IsRegistered(type))
            {
                LogError($"{caller}: {kind} '{type.FullName}' is already registered");
                return false;
            }

            if (type.IsAbstract || type.GetConstructor(Type.EmptyTypes) is null)
            {
                LogError($"{caller}: '{type.FullName}' needs a public parameterless constructor");
                return false;
            }

            if (Activator.CreateInstance(type) is not TMod instance)
            {
                LogError($"{caller}: '{type.FullName}' could not be created as a {typeof(TMod).Name}");
                return false;
            }

            if (!registerMeta(instance))
                return false;

            return RegisterContent(caller, kind, type, baseType, register);
        }
        catch (Exception e)
        {
            LogError($"{caller}: mod {kind} '{type.FullName}' failed: {e}");
            return false;
        }
    }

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

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool RegisterZone(ZoneDefinition zone) =>
        RegisterZone(Assembly.GetCallingAssembly(), zone);

    public static bool RegisterZone(Assembly owner, ZoneDefinition zone)
    {
        try
        {
            if (!ZoneRegistry.TryRegister(zone, owner, out string error))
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

    public static bool AddEnemyToZone(string zoneId, EnemyTypes enemyType)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(zoneId) || !ZoneRegistry.TryResolve(zoneId, out ZoneManager.ZoneIDs zone))
            {
                LogError($"{nameof(AddEnemyToZone)}: zone '{zoneId}' is not a registered zone or a vanilla ZoneIDs name");
                return false;
            }

            return AddEnemyToZone(zone, enemyType);
        }
        catch (Exception e)
        {
            LogError($"{nameof(AddEnemyToZone)}('{zoneId}', {enemyType}) failed: {e}");
            return false;
        }
    }

    public static bool AddEnemyToZone(ZoneManager.ZoneIDs zone, EnemyTypes enemyType)
    {
        try
        {
            if (!ZoneRegistry.TryAddEnemy(zone, enemyType, out string error))
            {
                LogError($"{nameof(AddEnemyToZone)}: {error}");
                return false;
            }

            LogInfo($"enemy {(int)enemyType} added to zone {(int)zone}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(AddEnemyToZone)}({zone}, {enemyType}) failed: {e}");
            return false;
        }
    }

    public static EvolutionRequirement RequirePassive<TPassive>(int beyondMax = 0) where TPassive : PassiveItem =>
        new(EvolutionRequirement.ItemCategory.Passive, typeof(TPassive), beyondMax);

    public static EvolutionRequirement RequireWeapon<TWeapon>(int beyondMax = 0) where TWeapon : Weapon =>
        new(EvolutionRequirement.ItemCategory.Weapon, typeof(TWeapon), beyondMax);

    public static bool RegisterEvolution<TWeapon, TRequired>(int beyondMax = 0) where TWeapon : Weapon
    {
        EvolutionRequirement.ItemCategory category;
        if (typeof(PassiveItem).IsAssignableFrom(typeof(TRequired)))
            category = EvolutionRequirement.ItemCategory.Passive;
        else if (typeof(Weapon).IsAssignableFrom(typeof(TRequired)))
            category = EvolutionRequirement.ItemCategory.Weapon;
        else
        {
            LogError($"{nameof(RegisterEvolution)}: '{typeof(TRequired).FullName}' must be a PassiveItem or Weapon");
            return false;
        }

        return RegisterEvolution(typeof(TWeapon), new EvolutionRequirement(category, typeof(TRequired), beyondMax));
    }

    public static bool RegisterEvolution(Type weaponType, params EvolutionRequirement[] requirements)
    {
        try
        {
            if (!EvolutionRegistry.TryRegister(weaponType, requirements, out string error))
            {
                LogError($"{nameof(RegisterEvolution)}: {error}");
                return false;
            }

            LogInfo($"evolution registered for '{weaponType.FullName}' ({requirements.Length} requirement(s))");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterEvolution)}('{weaponType?.FullName}') failed: {e}");
            return false;
        }
    }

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

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool RegisterEnemy(EnemyDefinition enemy) =>
        RegisterEnemy(Assembly.GetCallingAssembly(), enemy);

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

    [MethodImpl(MethodImplOptions.NoInlining)]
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
        }

        return assembly.GetName().Name ?? "<unknown>";
    }
}
