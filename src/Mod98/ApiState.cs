using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using DesktopSurvivor.Managers;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors.DesktopSurvivors.Pools;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Pools;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

internal sealed class ApiState
{
    internal const int FirstReservedItemId = 9000;

    internal const int FirstReservedSoundId = 10000;

    internal static ApiState Instance { get; } = new ApiState();

    private readonly Dictionary<string, Texture2D> sprites = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SoundEffect> sounds = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<Type> weaponTypes = new();
    private readonly List<Type> passiveTypes = new();
    private readonly List<Type> itemDropTypes = new();

    private readonly Dictionary<int, string> reservedItemIds = new();
    private readonly Dictionary<Type, ItemIDs> itemIds = new();
    private readonly HashSet<ItemIDs> claimedItemIds = new();
    private readonly Dictionary<Type, string> weaponTitles = new();
    private int nextItemId = FirstReservedItemId;

    private readonly HashSet<int> reservedSoundIds = new();
    private int nextSoundId = FirstReservedSoundId;

    internal bool HasUnresolvedItemIds { get; private set; }

    private ApiState()
    {
    }

    internal bool RegisterSprite(string assetName, Texture2D texture)
    {
        bool replaced = sprites.ContainsKey(assetName);
        sprites[assetName] = texture;
        return replaced;
    }

    internal bool TryGetSprite(string assetName, out Texture2D? texture) =>
        sprites.TryGetValue(assetName, out texture);

    internal bool RegisterSound(string assetName, SoundEffect sound)
    {
        bool replaced = sounds.ContainsKey(assetName);
        sounds[assetName] = sound;
        return replaced;
    }

    internal bool TryGetSound(string assetName, out SoundEffect? sound) =>
        sounds.TryGetValue(assetName, out sound);

    internal bool RegisterWeapon(Type weaponType) =>
        RegisterContentType(weaponTypes, WeaponLookup.WeaponTypes, weaponType);

    internal bool RegisterPassive(Type passiveType) =>
        RegisterContentType(passiveTypes, PassiveLookup.PassiveTypes, passiveType);

    internal bool RegisterItemDrop(Type itemDropType) =>
        RegisterContentType(itemDropTypes, ItemDropLookup.ItemDropTypes, itemDropType);

    private bool RegisterContentType(List<Type> registered, List<Type>? gameLookup, Type type)
    {
        if (registered.Contains(type))
            return false;

        registered.Add(type);
        AddToLookup(gameLookup, type);
        AddToItemPool();
        TrackItemId(type);
        ReportIdCollisions();
        return true;
    }

    internal int ReserveItemId(string modId)
    {
        while (IsItemIdTaken(nextItemId))
            nextItemId++;

        int id = nextItemId++;
        reservedItemIds[id] = modId;
        return id;
    }

    internal SoundID ReserveSoundId()
    {
        while (nextSoundId < int.MaxValue)
        {
            int raw = nextSoundId++;
            if (Enum.IsDefined((SoundID)raw))
                continue;

            if (!reservedSoundIds.Add(raw))
                continue;

            return (SoundID)raw;
        }

        throw new InvalidOperationException("no free custom sound id left");
    }

    internal bool IsReservedSoundId(SoundID id) => reservedSoundIds.Contains((int)id);

    internal bool IsItemIdTaken(int rawId) =>
        reservedItemIds.ContainsKey(rawId) || IsRegisteredItem((ItemIDs)rawId);

    internal bool IsWeaponRegistered(Type type) => weaponTypes.Contains(type);

    internal bool IsPassiveRegistered(Type type) => passiveTypes.Contains(type);

    internal bool IsItemDropRegistered(Type type) => itemDropTypes.Contains(type);

    internal void ReportIdCollisions()
    {
        try
        {
            var seen = new Dictionary<ItemIDs, Type>();

            foreach (Type type in AllRegisteredTypes())
            {
                if (!itemIds.TryGetValue(type, out ItemIDs id))
                    continue;

                if (seen.TryGetValue(id, out Type? other) && other != type)
                {
                    Mod98Plugin.LogError(
                        $"ItemID {(int)id} is used by both '{other.FullName}' and '{type.FullName}'; one will shadow the other");
                    continue;
                }

                seen[id] = type;
            }
        }
        catch (Exception)
        {
        }
    }

    internal bool IsRegisteredItem(ItemIDs id) => claimedItemIds.Contains(id);

    internal bool IsRegisteredWeapon(ItemIDs id)
    {
        foreach (Type type in weaponTypes)
            if (itemIds.TryGetValue(type, out ItemIDs registered) && registered == id)
                return true;

        return false;
    }

    internal bool TryGetWeaponItemId(string? name, out ItemIDs id)
    {
        id = default;

        if (string.IsNullOrWhiteSpace(name))
            return false;

        string wanted = name.Trim();

        foreach (Type type in weaponTypes)
        {
            if (itemIds.TryGetValue(type, out ItemIDs candidate) &&
                string.Equals(type.Name, wanted, StringComparison.OrdinalIgnoreCase))
            {
                id = candidate;
                return true;
            }
        }

        if (int.TryParse(wanted, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numeric) &&
            IsRegisteredWeapon((ItemIDs)numeric))
        {
            id = (ItemIDs)numeric;
            return true;
        }

        foreach (Type type in weaponTypes)
        {
            if (itemIds.TryGetValue(type, out ItemIDs candidate) &&
                weaponTitles.TryGetValue(type, out string? title) &&
                string.Equals(title, wanted, StringComparison.OrdinalIgnoreCase))
            {
                id = candidate;
                return true;
            }
        }

        return false;
    }

    private void TrackItemId(Type type)
    {
        if (TryReadItemMetadata(type, out ItemIDs id, out string? title))
        {
            itemIds[type] = id;
            claimedItemIds.Add(id);
            if (!string.IsNullOrEmpty(title))
                weaponTitles[type] = title;
            return;
        }

        HasUnresolvedItemIds = true;
        Mod98Plugin.LogWarning(
            $"item '{type.FullName}': ItemID could not be read; save entries with numeric ids are kept this session");
    }

    internal void AddRegisteredItems(AllItemPool? pool)
    {
        if (pool?.allItems is null)
            return;

        foreach (Type type in AllRegisteredTypes())
        {
            try
            {
                if (pool.allItems.Any(item => item is not null && item.GetType() == type))
                    continue;

                if (Activator.CreateInstance(type) is IPoolable item)
                    pool.allItems.Add(item);
            }
            catch (Exception)
            {
            }
        }
    }

    private void AddToItemPool()
    {
        try
        {
            AddRegisteredItems(AllItemPool.Instance);
        }
        catch (Exception)
        {
        }
    }

    private IEnumerable<Type> AllRegisteredTypes() =>
        weaponTypes.Concat(passiveTypes).Concat(itemDropTypes);

    private static bool TryReadItemMetadata(Type type, out ItemIDs id, out string? weaponTitle)
    {
        id = default;
        weaponTitle = null;

        try
        {
            object? instance = Activator.CreateInstance(type);
            if (instance is Weapon weapon)
                weaponTitle = weapon.Title;

            if (instance is IPoolable poolable)
            {
                id = poolable.ItemID;
                return true;
            }

            if (instance is ItemDrop drop)
            {
                id = drop.ItemDropType;
                return true;
            }
        }
        catch (Exception)
        {
        }

        return false;
    }

    private static void AddToLookup(List<Type>? lookup, Type type)
    {
        if (lookup is not null && !lookup.Contains(type))
            lookup.Add(type);
    }
}
