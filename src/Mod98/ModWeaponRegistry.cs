using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>
/// Assigns the item id and icon slot of a <see cref="ModWeapon"/>. Both are stable across sessions:
/// the id is a hash of the owning assembly and type name, not a load-order counter.
/// </summary>
internal static class ModWeaponRegistry
{
    /// <summary>First id handed out automatically; above the 9000 range of <see cref="Api.ReserveItemId()"/>.</summary>
    internal const int FirstAutoItemId = 10000;

    /// <summary>Last id handed out automatically.</summary>
    internal const int LastAutoItemId = 1_000_000;

    private const int AutoItemIdCount = LastAutoItemId - FirstAutoItemId + 1;

    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    private static readonly Dictionary<Type, ItemIDs> ItemIds = new();
    private static readonly Dictionary<Type, int> IconSlots = new();

    /// <summary>Library text of every registered weapon type, consumed by <see cref="LibraryPatch"/>.</summary>
    private static readonly Dictionary<Type, (string Title, string Text)> LoreEntries = new();

    /// <summary>Library title and text of the registered weapon types; empty text means no entry.</summary>
    internal static IReadOnlyDictionary<Type, (string Title, string Text)> LoreItems => LoreEntries;

    /// <summary>Reserves the icon and the deterministic item id for one weapon type; all or nothing.</summary>
    /// <param name="type">Concrete <see cref="ModWeapon"/> type.</param>
    /// <param name="owner">Assembly the weapon and its texture belong to.</param>
    /// <param name="texturePath">Texture relative to <paramref name="owner"/>.</param>
    /// <param name="loreTitle">Library title; null or empty is stored as an empty string.</param>
    /// <param name="lore">Library text; empty means <see cref="LibraryPatch"/> adds no entry.</param>
    /// <returns>false when the type was registered before, the texture is unusable, or the atlas is already built.</returns>
    internal static bool Register(
        Type type,
        Assembly owner,
        string texturePath,
        string? loreTitle = null,
        string? lore = null)
    {
        if (type is null)
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: weapon type is null");
            return false;
        }

        if (owner is null)
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: owner assembly of '{type.FullName}' is null");
            return false;
        }

        if (ItemIds.ContainsKey(type))
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: weapon '{type.FullName}' is already registered");
            return false;
        }

        if (string.IsNullOrWhiteSpace(texturePath))
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: weapon '{type.FullName}' has an empty texture path");
            return false;
        }

        string path = Path.HasExtension(texturePath) ? texturePath : texturePath + ".png";

        // Allocation is pure: nothing is committed until the icon is accepted too.
        ItemIDs itemId;
        try
        {
            itemId = AllocateItemId(type, owner);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: weapon '{type.FullName}': {e.Message}");
            return false;
        }

        Color[]? pixels = Api.LoadPixels(owner, path, out int width, out int height);
        if (pixels is null)
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: weapon '{type.FullName}': texture '{path}' could not be loaded");
            return false;
        }

        // The overload with explicit dimensions rejects anything that is not 36x36.
        int slot = Api.RegisterWeaponIcon(pixels, width, height);
        if (slot < 0)
        {
            Mod98Plugin.LogError($"{nameof(ModWeaponRegistry)}: weapon '{type.FullName}': icon '{path}' was rejected");
            return false;
        }

        ItemIds[type] = itemId;
        IconSlots[type] = slot;
        LoreEntries[type] = (loreTitle ?? string.Empty, lore ?? string.Empty);

        Mod98Plugin.LogInfo(
            $"mod weapon '{type.FullName}': item id {(int)itemId}, icon slot {slot}, texture '{path}'" +
            (string.IsNullOrEmpty(lore) ? "" : ", library lore"));
        return true;
    }

    /// <summary>Item id assigned to a registered weapon type.</summary>
    /// <exception cref="InvalidOperationException">The type was not registered through <see cref="Api.RegisterWeapon{T}"/>.</exception>
    internal static ItemIDs ItemId(Type type)
    {
        if (ItemIds.TryGetValue(type, out ItemIDs id))
            return id;

        throw new InvalidOperationException(
            $"weapon '{type.FullName}' has no item id; register it with {nameof(Api.RegisterWeapon)}<T>()");
    }

    /// <summary>Atlas column assigned to a registered weapon type.</summary>
    /// <exception cref="InvalidOperationException">The type was not registered through <see cref="Api.RegisterWeapon{T}"/>.</exception>
    internal static int IconSlot(Type type)
    {
        if (IconSlots.TryGetValue(type, out int slot))
            return slot;

        throw new InvalidOperationException(
            $"weapon '{type.FullName}' has no icon slot; register it with {nameof(Api.RegisterWeapon)}<T>()");
    }

    /// <summary>True when a type already went through <see cref="Register"/>.</summary>
    internal static bool IsRegistered(Type type) => ItemIds.ContainsKey(type);

    /// <summary>
    /// FNV-1a of the mod assembly name and the full type name, mapped into
    /// <see cref="FirstAutoItemId"/>..<see cref="LastAutoItemId"/>; collisions probe forward by one.
    /// </summary>
    private static ItemIDs AllocateItemId(Type type, Assembly owner)
    {
        string ownerName = owner.GetName().Name ?? "<unknown>";
        string typeName = type.FullName ?? type.Name;
        uint hash = Fnv1a(ownerName + ":" + typeName);

        int raw = FirstAutoItemId + (int)(hash % AutoItemIdCount);

        for (int probe = 0; probe < AutoItemIdCount; probe++)
        {
            if (!IsItemIdTaken(raw))
                return (ItemIDs)raw;

            Mod98Plugin.LogWarning(
                $"weapon '{type.FullName}': item id {raw} is already taken, probing {(raw == LastAutoItemId ? FirstAutoItemId : raw + 1)}");
            raw = raw == LastAutoItemId ? FirstAutoItemId : raw + 1;
        }

        throw new InvalidOperationException("no free automatic item id left");
    }

    /// <summary>A vanilla value, an id handed out by <see cref="Api.ReserveItemId()"/>, or another mod item already claims it.</summary>
    private static bool IsItemIdTaken(int rawId) =>
        Enum.IsDefined((ItemIDs)rawId) ||
        ApiState.Instance.IsItemIdTaken(rawId) ||
        ItemIds.ContainsValue((ItemIDs)rawId);

    private static uint Fnv1a(string text)
    {
        uint hash = FnvOffsetBasis;

        unchecked
        {
            foreach (byte b in Encoding.UTF8.GetBytes(text))
            {
                hash ^= b;
                hash *= FnvPrime;
            }
        }

        return hash;
    }
}
