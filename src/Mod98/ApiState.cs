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

/// <summary>State behind the <see cref="Api"/> facade: assets, registered types and reserved item ids.</summary>
internal sealed class ApiState
{
    internal const int FirstReservedItemId = 9000;

    /// <summary>Custom sound ids start here, above every vanilla <see cref="SoundID"/>.</summary>
    internal const int FirstReservedSoundId = 10000;

    internal static ApiState Instance { get; } = new ApiState();

    private readonly Dictionary<string, Texture2D> sprites = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SoundEffect> sounds = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<Type> weaponTypes = new();
    private readonly List<Type> passiveTypes = new();
    private readonly List<Type> itemDropTypes = new();

    private readonly Dictionary<int, string> reservedItemIds = new();
    private readonly Dictionary<Type, ItemIDs> itemIds = new();
    private int nextItemId = FirstReservedItemId;

    private readonly HashSet<int> reservedSoundIds = new();
    private int nextSoundId = FirstReservedSoundId;

    /// <summary>True when a registered item could not be constructed, so its ItemID is unknown.</summary>
    internal bool HasUnresolvedItemIds { get; private set; }

    private ApiState()
    {
    }

    /// <summary>True if another mod already took the name.</summary>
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

    internal bool RegisterWeapon(Type weaponType)
    {
        if (weaponTypes.Contains(weaponType))
            return false;

        weaponTypes.Add(weaponType);
        AddToLookup(WeaponLookup.WeaponTypes, weaponType);
        AddToItemPool();
        TrackItemId(weaponType);
        ReportIdCollisions();
        return true;
    }

    internal bool RegisterPassive(Type passiveType)
    {
        if (passiveTypes.Contains(passiveType))
            return false;

        passiveTypes.Add(passiveType);
        AddToLookup(PassiveLookup.PassiveTypes, passiveType);
        AddToItemPool();
        TrackItemId(passiveType);
        ReportIdCollisions();
        return true;
    }

    internal bool RegisterItemDrop(Type itemDropType)
    {
        if (itemDropTypes.Contains(itemDropType))
            return false;

        itemDropTypes.Add(itemDropType);
        AddToLookup(ItemDropLookup.ItemDropTypes, itemDropType);
        AddToItemPool();
        TrackItemId(itemDropType);
        ReportIdCollisions();
        return true;
    }

    /// <summary>
    /// Returns the first free id at or above <see cref="FirstReservedItemId"/>.
    /// An id is taken if it was handed out earlier or is claimed by a registered item.
    /// </summary>
    internal int ReserveItemId(string modId)
    {
        while (reservedItemIds.ContainsKey(nextItemId) || IsClaimedByRegisteredItem(nextItemId))
            nextItemId++;

        int id = nextItemId++;
        reservedItemIds[id] = modId;
        return id;
    }

    /// <summary>
    /// Returns the first free custom sound id at or above <see cref="FirstReservedSoundId"/>.
    /// Vanilla values and ids handed out earlier are skipped.
    /// </summary>
    /// <exception cref="InvalidOperationException">No custom sound id is left.</exception>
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

    /// <summary>True if <see cref="ReserveSoundId"/> handed out this id and it was not used before.</summary>
    internal bool IsReservedSoundId(SoundID id) => reservedSoundIds.Contains((int)id);

    /// <summary>True if an item id was reserved by a mod or is claimed by a registered item.</summary>
    internal bool IsItemIdTaken(int rawId) =>
        reservedItemIds.ContainsKey(rawId) || IsClaimedByRegisteredItem(rawId);

    /// <summary>True if the type already went through the normal weapon registration path.</summary>
    internal bool IsWeaponRegistered(Type type) => weaponTypes.Contains(type);

    /// <summary>True if the type already went through the normal passive registration path.</summary>
    internal bool IsPassiveRegistered(Type type) => passiveTypes.Contains(type);

    /// <summary>True if the type already went through the normal item drop registration path.</summary>
    internal bool IsItemDropRegistered(Type type) => itemDropTypes.Contains(type);

    private bool IsClaimedByRegisteredItem(int rawId)
    {
        var id = (ItemIDs)rawId;
        foreach (ItemIDs claimed in itemIds.Values)
            if (claimed == id)
                return true;

        return false;
    }

    /// <summary>
    /// Two registered items that claim the same enum value would shadow each other silently,
    /// so collisions are reported on registration.
    /// </summary>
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
            // Collision reporting is diagnostic; a failure here is ignored.
        }
    }

    /// <summary>True if a mod registered this item id; the save sanitizer relies on it.</summary>
    internal bool IsRegisteredItem(ItemIDs id) => itemIds.ContainsValue(id);

    /// <summary>True if a weapon registered through <see cref="Api.RegisterWeapon(Type)"/> claims <paramref name="id"/>.</summary>
    internal bool IsRegisteredWeapon(ItemIDs id)
    {
        foreach (Type type in weaponTypes)
            if (itemIds.TryGetValue(type, out ItemIDs registered) && registered == id)
                return true;

        return false;
    }

    /// <summary>
    /// Finds a registered weapon by type name, numeric item id or title.
    /// Only weapons whose item id is known take part.
    /// </summary>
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

        // A pack may name a weapon the way a save does; only a registered id is accepted.
        if (int.TryParse(wanted, NumberStyles.Integer, CultureInfo.InvariantCulture, out int numeric) &&
            IsRegisteredWeapon((ItemIDs)numeric))
        {
            id = (ItemIDs)numeric;
            return true;
        }

        // The title is readable only from an instance; this pass runs only when the type name missed.
        foreach (Type type in weaponTypes)
        {
            if (!itemIds.TryGetValue(type, out ItemIDs candidate))
                continue;

            try
            {
                if (Activator.CreateInstance(type) is Weapon weapon &&
                    string.Equals(weapon.Title, wanted, StringComparison.OrdinalIgnoreCase))
                {
                    id = candidate;
                    return true;
                }
            }
            catch (Exception)
            {
                // A weapon that cannot be constructed has no readable title.
            }
        }

        return false;
    }

    /// <summary>Reads an item id once, at registration, and remembers it for the save sanitizer.</summary>
    private void TrackItemId(Type type)
    {
        if (TryReadItemId(type, out ItemIDs id))
        {
            itemIds[type] = id;
            return;
        }

        HasUnresolvedItemIds = true;
        Mod98Plugin.LogWarning(
            $"item '{type.FullName}': ItemID could not be read; save entries with numeric ids are kept this session");
    }

    /// <summary>Called after every <c>AllItemPool.Reset()</c>, which rebuilds the item list.</summary>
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
                // A type that fails to construct is skipped.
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
            // The pool is created later; Reset() adds the items then.
        }
    }

    private IEnumerable<Type> AllRegisteredTypes() =>
        weaponTypes.Concat(passiveTypes).Concat(itemDropTypes);

    /// <summary>Reads the item id from <c>IPoolable.ItemID</c> or from <c>ItemDrop.ItemDropType</c>.</summary>
    private static bool TryReadItemId(Type type, out ItemIDs id)
    {
        id = default;

        try
        {
            object? instance = Activator.CreateInstance(type);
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
