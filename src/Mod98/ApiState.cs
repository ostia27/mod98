using System;
using System.Collections.Generic;
using System.Linq;
using DesktopSurvivor.Managers;
using DesktopSurvivors.Behaviors.Pickup;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.DesktopSurvivors.Pools;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Pools;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>
/// API state: assets, registered types and handed-out item ids.
/// <see cref="Api"/> is a thin static wrapper; the mechanics live here.
/// </summary>
internal sealed class ApiState
{
    internal const int FirstReservedItemId = 9000;

    internal static ApiState Instance { get; } = new ApiState();

    private readonly Dictionary<string, Texture2D> sprites = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SoundEffect> sounds = new(StringComparer.OrdinalIgnoreCase);

    private readonly List<Type> weaponTypes = new();
    private readonly List<Type> passiveTypes = new();
    private readonly List<Type> itemDropTypes = new();

    private readonly Dictionary<int, string> reservedItemIds = new();
    private int nextItemId = FirstReservedItemId;

    private ApiState()
    {
    }

    // ------------------------------------------------------------------ assets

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

    // ------------------------------------------------------------------ items

    internal bool RegisterWeapon(Type weaponType)
    {
        if (weaponTypes.Contains(weaponType))
            return false;

        weaponTypes.Add(weaponType);
        AddToLookup(WeaponLookup.WeaponTypes, weaponType);
        AddToItemPool();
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

    private bool IsClaimedByRegisteredItem(int rawId)
    {
        var id = (ItemIDs)rawId;
        foreach (Type type in AllRegisteredTypes())
            if (TryReadItemId(type, out ItemIDs claimed) && claimed == id)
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

            foreach ((int id, string owner) in reservedItemIds)
            {
                if (!seen.ContainsKey((ItemIDs)id))
                    seen[(ItemIDs)id] = null!;
            }
            foreach (Type type in AllRegisteredTypes())
            {
                if (!TryReadItemId(type, out ItemIDs id))
                    continue;

                if (seen.TryGetValue(id, out Type? other) && other != type)
                    Mod98Plugin.LogError(
                        $"ItemID {(int)id} is used by both '{other.FullName}' and '{type.FullName}'; one will shadow the other");
                else
                    seen[id] = type;
            }
        }
        catch (Exception)
        {
            // Diagnostics must not block registration.
        }
    }

    /// <summary>True if a mod registered this item id; the save sanitizer relies on it.</summary>
    internal bool IsRegisteredItem(ItemIDs id)
    {
        foreach (Type type in AllRegisteredTypes())
            if (TryReadItemId(type, out ItemIDs claimed) && claimed == id)
                return true;

        return false;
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
                // One broken mod type must not break the game.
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
            // The pool does not exist yet; items are added after its Reset().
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
            // A type without a parameterless constructor cannot be a registered item.
        }

        return false;
    }

    private static void AddToLookup(List<Type>? lookup, Type type)
    {
        if (lookup is not null && !lookup.Contains(type))
            lookup.Add(type);
    }
}
