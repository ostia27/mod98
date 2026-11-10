using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>
/// Assigns the item id, the icon slot or the drop sprite of a <see cref="ModWeapon"/>, <see cref="ModPassive"/> or
/// <see cref="ModItemDrop"/>. The id is a hash of the owning assembly and the type name rather than a load-order
/// counter, so it is stable across sessions; weapons, passives and drops share one id space, so a type never takes
/// the id of another mod item, of a reserved id or of a vanilla item.
/// </summary>
internal static class ModItemRegistry
{
    /// <summary>First id handed out automatically; above the 9000 range of <see cref="Api.ReserveItemId()"/>.</summary>
    internal const int FirstAutoItemId = 10000;

    /// <summary>Last id handed out automatically.</summary>
    internal const int LastAutoItemId = 1_000_000;

    /// <summary>Vanilla 48x48 item cell of <c>Spr_Common_Items</c> a drop without a texture falls back to.</summary>
    internal static readonly Rectangle DefaultDropRect = new(0, 0, 48, 48);

    /// <summary>Atlas mod drop icons are appended to: 32x32 cells, the same extension path passive icons use.</summary>
    private const SpriteID DropAtlas = SpriteID.Spr_UI_PassiveIcons;

    /// <summary>Edge of one drop icon cell, equal to the passive icon cell the atlas is laid out in.</summary>
    private const int DropCell = IconAtlas.PassiveCell;

    private const int AutoItemIdCount = LastAutoItemId - FirstAutoItemId + 1;

    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    private static readonly Dictionary<Type, ItemIDs> ItemIds = new();
    private static readonly Dictionary<Type, int> WeaponIconSlots = new();
    private static readonly Dictionary<Type, int> PassiveIconSlots = new();
    private static readonly Dictionary<Type, DropSprite> DropSprites = new();

    /// <summary>Library text of every registered weapon type, consumed by <see cref="LibraryPatch"/>.</summary>
    private static readonly Dictionary<Type, (string Title, string Text)> LoreEntries = new();

    /// <summary>Library title and text of the registered weapon types; empty text means no entry.</summary>
    internal static IReadOnlyDictionary<Type, (string Title, string Text)> LoreItems => LoreEntries;

    /// <summary>Atlas and rectangle a registered drop is drawn from.</summary>
    internal readonly struct DropSprite
    {
        private DropSprite(SpriteID atlas, Rectangle rect, int iconSlot)
        {
            Atlas = atlas;
            Rect = rect;
            IconSlot = iconSlot;
        }

        /// <summary>Atlas the rectangle belongs to.</summary>
        internal SpriteID Atlas { get; }

        /// <summary>Source rectangle inside <see cref="Atlas"/>.</summary>
        internal Rectangle Rect { get; }

        /// <summary>Cell of <see cref="DropAtlas"/>, or -1 when the vanilla cell is used.</summary>
        internal int IconSlot { get; }

        /// <summary>Shared item atlas and the vanilla cell used when the drop has no usable texture.</summary>
        internal static DropSprite Vanilla() => new(SpriteID.Spr_Common_Items, DefaultDropRect, -1);

        /// <summary>Cell of the extended passive atlas holding the mod icon.</summary>
        internal static DropSprite Custom(int iconSlot) =>
            new(DropAtlas, new Rectangle(iconSlot * DropCell, 0, DropCell, DropCell), iconSlot);
    }

    /// <summary>
    /// Texture path of a type relative to its mod DLL: <c>&lt;namespace with slashes&gt;/&lt;class name&gt;.png</c>,
    /// with <c>.png</c> appended when the path has no extension.
    /// </summary>
    internal static string DefaultTexturePath(Type type)
    {
        string name = type.Name;
        string path = string.IsNullOrEmpty(type.Namespace) ? name : type.Namespace.Replace('.', '/') + "/" + name;

        return Path.HasExtension(path) ? path : path + ".png";
    }

    /// <summary>Reserves the icon and the deterministic item id of one weapon type; all or nothing.</summary>
    /// <param name="type">Concrete <see cref="ModWeapon"/> type.</param>
    /// <param name="owner">Assembly the weapon and its texture belong to.</param>
    /// <param name="texturePath">36x36 icon relative to <paramref name="owner"/>.</param>
    /// <param name="loreTitle">Library title; null or empty is stored as an empty string.</param>
    /// <param name="lore">Library text; empty means <see cref="LibraryPatch"/> adds no entry.</param>
    /// <returns>false when the type was registered before, the texture is unusable, or the atlas is already built.</returns>
    internal static bool RegisterWeapon(
        Type type,
        Assembly owner,
        string texturePath,
        string? loreTitle = null,
        string? lore = null)
    {
        if (!TryValidate(type, owner, "weapon", texturePath, out string path))
            return false;

        ItemIDs itemId;
        try
        {
            itemId = AllocateItemId(type, owner);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: weapon '{type.FullName}': {e.Message}");
            return false;
        }

        Color[]? pixels = Api.LoadPixels(owner, path, out int width, out int height);
        if (pixels is null)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: weapon '{type.FullName}': texture '{path}' could not be loaded");
            return false;
        }

        // The overload with explicit dimensions rejects anything that is not 36x36.
        int slot = Api.RegisterWeaponIcon(pixels, width, height);
        if (slot < 0)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: weapon '{type.FullName}': icon '{path}' was rejected");
            return false;
        }

        ItemIds[type] = itemId;
        WeaponIconSlots[type] = slot;
        LoreEntries[type] = (loreTitle ?? string.Empty, lore ?? string.Empty);

        Mod98Plugin.LogInfo(
            $"mod weapon '{type.FullName}': item id {(int)itemId}, icon slot {slot}, texture '{path}'" +
            (string.IsNullOrEmpty(lore) ? "" : ", library lore"));
        return true;
    }

    /// <summary>Reserves the 32x32 icon and the deterministic item id of one passive type; all or nothing.</summary>
    /// <param name="type">Concrete <see cref="ModPassive"/> type.</param>
    /// <param name="owner">Assembly the passive and its texture belong to.</param>
    /// <param name="texturePath">32x32 icon relative to <paramref name="owner"/>.</param>
    /// <returns>false when the type was registered before, the texture is unusable, or the atlas is already built.</returns>
    internal static bool RegisterPassive(Type type, Assembly owner, string texturePath)
    {
        if (!TryValidate(type, owner, "passive", texturePath, out string path))
            return false;

        ItemIDs itemId;
        try
        {
            itemId = AllocateItemId(type, owner);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: passive '{type.FullName}': {e.Message}");
            return false;
        }

        Color[]? pixels = Api.LoadPixels(owner, path, out int width, out int height);
        if (pixels is null)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: passive '{type.FullName}': texture '{path}' could not be loaded");
            return false;
        }

        // The overload with explicit dimensions rejects anything that is not 32x32.
        int slot = Api.RegisterPassiveIcon(pixels, width, height);
        if (slot < 0)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: passive '{type.FullName}': icon '{path}' was rejected");
            return false;
        }

        ItemIds[type] = itemId;
        PassiveIconSlots[type] = slot;

        Mod98Plugin.LogInfo($"mod passive '{type.FullName}': item id {(int)itemId}, icon slot {slot}, texture '{path}'");
        return true;
    }

    /// <summary>
    /// Reserves the deterministic item id of one drop type and its 32x32 icon when the texture exists. A drop without
    /// a usable texture keeps the vanilla <see cref="DefaultDropRect"/> cell instead of failing, because its in-world
    /// sprite is created by the mod while this sprite pair only feeds the Discovery entry.
    /// </summary>
    /// <param name="type">Concrete <see cref="ModItemDrop"/> type.</param>
    /// <param name="owner">Assembly the drop and its texture belong to.</param>
    /// <param name="texturePath">Optional 32x32 icon relative to <paramref name="owner"/>; empty means vanilla art.</param>
    /// <returns>false when the type was registered before or no item id could be allocated.</returns>
    internal static bool RegisterItemDrop(Type type, Assembly owner, string texturePath)
    {
        if (!TryValidate(type, owner, "item drop", texturePath: null, out _))
            return false;

        ItemIDs itemId;
        try
        {
            itemId = AllocateItemId(type, owner);
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: item drop '{type.FullName}': {e.Message}");
            return false;
        }

        DropSprite sprite = LoadDropSprite(type, owner, texturePath);

        ItemIds[type] = itemId;
        DropSprites[type] = sprite;

        Mod98Plugin.LogInfo(sprite.IconSlot >= 0
            ? $"mod item drop '{type.FullName}': item id {(int)itemId}, icon cell {sprite.IconSlot} of {DropAtlas}"
            : $"mod item drop '{type.FullName}': item id {(int)itemId}, vanilla {DefaultDropRect.Width}x{DefaultDropRect.Height} cell of {sprite.Atlas}");
        return true;
    }

    /// <summary>Item id assigned to a registered weapon, passive or drop type.</summary>
    /// <exception cref="InvalidOperationException">The type was not registered through one of the <c>RegisterMod</c> paths.</exception>
    internal static ItemIDs ItemId(Type type)
    {
        if (ItemIds.TryGetValue(type, out ItemIDs id))
            return id;

        throw new InvalidOperationException(
            $"'{type.FullName}' has no item id; register it with Api.RegisterWeapon/RegisterPassive/RegisterItemDrop<T>()");
    }

    /// <summary>Atlas column assigned to a registered weapon type.</summary>
    /// <exception cref="InvalidOperationException">The type was not registered through <see cref="Api.RegisterWeapon(Type)"/>.</exception>
    internal static int WeaponIconSlot(Type type)
    {
        if (WeaponIconSlots.TryGetValue(type, out int slot))
            return slot;

        throw new InvalidOperationException(
            $"weapon '{type.FullName}' has no icon slot; register it with {nameof(Api.RegisterWeapon)}<T>()");
    }

    /// <summary>Atlas column assigned to a registered passive type.</summary>
    /// <exception cref="InvalidOperationException">The type was not registered through <see cref="Api.RegisterPassive(Type)"/>.</exception>
    internal static int PassiveIconSlot(Type type)
    {
        if (PassiveIconSlots.TryGetValue(type, out int slot))
            return slot;

        throw new InvalidOperationException(
            $"passive '{type.FullName}' has no icon slot; register it with {nameof(Api.RegisterPassive)}<T>()");
    }

    /// <summary>Atlas and rectangle assigned to a registered drop type.</summary>
    /// <exception cref="InvalidOperationException">The type was not registered through <see cref="Api.RegisterItemDrop(Type)"/>.</exception>
    internal static DropSprite DropSpriteFor(Type type)
    {
        if (DropSprites.TryGetValue(type, out DropSprite sprite))
            return sprite;

        throw new InvalidOperationException(
            $"item drop '{type.FullName}' has no sprite; register it with {nameof(Api.RegisterItemDrop)}<T>()");
    }

    /// <summary>True when a type already went through one of the register paths.</summary>
    internal static bool IsRegistered(Type type) => ItemIds.ContainsKey(type);

    private static bool TryValidate(
        Type? type,
        Assembly? owner,
        string kind,
        string? texturePath,
        out string path)
    {
        path = string.Empty;

        if (type is null)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: {kind} type is null");
            return false;
        }

        if (owner is null)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: owner assembly of '{type.FullName}' is null");
            return false;
        }

        if (IsRegistered(type))
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: {kind} '{type.FullName}' is already registered");
            return false;
        }

        if (texturePath is null)
            return true;

        if (string.IsNullOrWhiteSpace(texturePath))
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: {kind} '{type.FullName}' has an empty texture path");
            return false;
        }

        path = PngPath(texturePath);
        return true;
    }

    /// <summary>
    /// Appends the drop icon to the passive atlas when the file exists. A missing texture is not an error: the drop
    /// then keeps the vanilla cell, and its in-world sprite is the mod's own business anyway.
    /// </summary>
    private static DropSprite LoadDropSprite(Type type, Assembly owner, string texturePath)
    {
        if (string.IsNullOrWhiteSpace(texturePath))
        {
            Mod98Plugin.LogInfo(
                $"mod item drop '{type.FullName}': no texture given, the discovery entry uses the vanilla " +
                $"{DefaultDropRect.Width}x{DefaultDropRect.Height} item cell");
            return DropSprite.Vanilla();
        }

        string path = PngPath(texturePath);

        if (!Api.AssetExists(owner, path))
        {
            Mod98Plugin.LogInfo(
                $"mod item drop '{type.FullName}': no texture at '{path}', the discovery entry uses the vanilla " +
                $"{DefaultDropRect.Width}x{DefaultDropRect.Height} item cell");
            return DropSprite.Vanilla();
        }

        Color[]? pixels = Api.LoadPixels(owner, path, out int width, out int height);
        if (pixels is null)
        {
            Mod98Plugin.LogWarning(
                $"mod item drop '{type.FullName}': texture '{path}' could not be loaded, using the vanilla item cell");
            return DropSprite.Vanilla();
        }

        int slot = Api.RegisterPassiveIcon(pixels, width, height);
        if (slot < 0)
        {
            Mod98Plugin.LogWarning(
                $"mod item drop '{type.FullName}': icon '{path}' was rejected, using the vanilla item cell");
            return DropSprite.Vanilla();
        }

        return DropSprite.Custom(slot);
    }

    /// <summary>Appends <c>.png</c> to a texture path that has no extension.</summary>
    private static string PngPath(string texturePath) =>
        Path.HasExtension(texturePath) ? texturePath : texturePath + ".png";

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
                $"'{type.FullName}': item id {raw} is already taken, probing {(raw == LastAutoItemId ? FirstAutoItemId : raw + 1)}");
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
