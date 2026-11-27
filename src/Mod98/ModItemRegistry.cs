using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;

using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

internal static class ModItemRegistry
{
    internal const int FirstAutoItemId = 10000;

    internal const int LastAutoItemId = 1_000_000;

    internal static readonly Rectangle DefaultDropRect = new(0, 0, 48, 48);

    private const SpriteID DropAtlas = SpriteID.Spr_UI_PassiveIcons;

    private const int DropCell = IconAtlas.PassiveCell;

    private const int AutoItemIdCount = LastAutoItemId - FirstAutoItemId + 1;

    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    private static readonly Dictionary<Type, ItemIDs> ItemIds = new();
    private static readonly HashSet<int> ClaimedItemIds = new();
    private static readonly Dictionary<Type, int> WeaponIconSlots = new();
    private static readonly Dictionary<Type, int> PassiveIconSlots = new();
    private static readonly Dictionary<Type, DropSprite> DropSprites = new();

    private static readonly Dictionary<Type, (string Title, string Text)> LoreEntries = new();

    internal static IReadOnlyDictionary<Type, (string Title, string Text)> LoreItems => LoreEntries;

    internal readonly record struct DropSprite(SpriteID Atlas, Rectangle Rect, int IconSlot)
    {
        internal static DropSprite Vanilla() => new(SpriteID.Spr_Common_Items, DefaultDropRect, -1);

        internal static DropSprite Custom(int iconSlot) =>
            new(DropAtlas, new Rectangle(iconSlot * DropCell, 0, DropCell, DropCell), iconSlot);
    }

    internal static string DefaultTexturePath(Type type)
    {
        string name = type.Name;
        string path = string.IsNullOrEmpty(type.Namespace) ? name : type.Namespace.Replace('.', '/') + "/" + name;

        return Api.EnsureExtension(path, ".png");
    }

    internal static bool RegisterWeapon(
        Type type,
        Assembly owner,
        string texturePath,
        string? loreTitle = null,
        string? lore = null)
    {
        if (!TryRegisterIconItem(type, owner, "weapon", texturePath, Api.RegisterWeaponIcon, out ItemIDs itemId, out int slot, out string path))
            return false;

        WeaponIconSlots[type] = slot;
        LoreEntries[type] = (loreTitle ?? string.Empty, lore ?? string.Empty);

        Mod98Plugin.LogInfo(
            $"mod weapon '{type.FullName}': item id {(int)itemId}, icon slot {slot}, texture '{path}'" +
            (string.IsNullOrEmpty(lore) ? "" : ", library lore"));
        return true;
    }

    internal static bool RegisterPassive(Type type, Assembly owner, string texturePath)
    {
        if (!TryRegisterIconItem(type, owner, "passive", texturePath, Api.RegisterPassiveIcon, out ItemIDs itemId, out int slot, out string path))
            return false;

        PassiveIconSlots[type] = slot;

        Mod98Plugin.LogInfo($"mod passive '{type.FullName}': item id {(int)itemId}, icon slot {slot}, texture '{path}'");
        return true;
    }

    private static bool TryRegisterIconItem(
        Type type,
        Assembly owner,
        string kind,
        string texturePath,
        Func<Color[], int, int, int> registerIcon,
        out ItemIDs itemId,
        out int slot,
        out string path)
    {
        itemId = default;
        slot = -1;

        if (!TryValidate(type, owner, kind, texturePath, out path))
            return false;

        if (!TryAllocateItemId(type, owner, kind, out itemId))
            return false;

        Color[]? pixels = Api.LoadPixels(owner, path, out int width, out int height);
        if (pixels is null)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: {kind} '{type.FullName}': texture '{path}' could not be loaded");
            return false;
        }

        slot = registerIcon(pixels, width, height);
        if (slot < 0)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: {kind} '{type.FullName}': icon '{path}' was rejected");
            return false;
        }

        RecordItemId(type, itemId);
        return true;
    }

    internal static bool RegisterItemDrop(Type type, Assembly owner, string texturePath)
    {
        if (!TryValidate(type, owner, "item drop", texturePath: null, out _))
            return false;

        if (!TryAllocateItemId(type, owner, "item drop", out ItemIDs itemId))
            return false;

        DropSprite sprite = LoadDropSprite(type, owner, texturePath);

        RecordItemId(type, itemId);
        DropSprites[type] = sprite;

        Mod98Plugin.LogInfo(sprite.IconSlot >= 0
            ? $"mod item drop '{type.FullName}': item id {(int)itemId}, icon cell {sprite.IconSlot} of {DropAtlas}"
            : $"mod item drop '{type.FullName}': item id {(int)itemId}, vanilla {DefaultDropRect.Width}x{DefaultDropRect.Height} cell of {sprite.Atlas}");
        return true;
    }

    internal static ItemIDs ItemId(Type type)
    {
        if (ItemIds.TryGetValue(type, out ItemIDs id))
            return id;

        throw new InvalidOperationException(
            $"'{type.FullName}' has no item id; register it with Api.RegisterWeapon/RegisterPassive/RegisterItemDrop<T>()");
    }

    internal static int WeaponIconSlot(Type type)
    {
        if (WeaponIconSlots.TryGetValue(type, out int slot))
            return slot;

        throw new InvalidOperationException(
            $"weapon '{type.FullName}' has no icon slot; register it with {nameof(Api.RegisterWeapon)}<T>()");
    }

    internal static int PassiveIconSlot(Type type)
    {
        if (PassiveIconSlots.TryGetValue(type, out int slot))
            return slot;

        throw new InvalidOperationException(
            $"passive '{type.FullName}' has no icon slot; register it with {nameof(Api.RegisterPassive)}<T>()");
    }

    internal static DropSprite DropSpriteFor(Type type)
    {
        if (DropSprites.TryGetValue(type, out DropSprite sprite))
            return sprite;

        throw new InvalidOperationException(
            $"item drop '{type.FullName}' has no sprite; register it with {nameof(Api.RegisterItemDrop)}<T>()");
    }

    internal static bool IsRegistered(Type type) => ItemIds.ContainsKey(type);

    internal static bool TryGetItemId(Type type, out ItemIDs id) => ItemIds.TryGetValue(type, out id);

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

        path = Api.EnsureExtension(texturePath, ".png");
        return true;
    }

    private static DropSprite LoadDropSprite(Type type, Assembly owner, string texturePath)
    {
        if (string.IsNullOrWhiteSpace(texturePath))
        {
            Mod98Plugin.LogInfo(
                $"mod item drop '{type.FullName}': no texture given, the discovery entry uses the vanilla " +
                $"{DefaultDropRect.Width}x{DefaultDropRect.Height} item cell");
            return DropSprite.Vanilla();
        }

        string path = Api.EnsureExtension(texturePath, ".png");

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

    private static void RecordItemId(Type type, ItemIDs itemId)
    {
        ItemIds[type] = itemId;
        ClaimedItemIds.Add((int)itemId);
    }

    private static bool TryAllocateItemId(Type type, Assembly owner, string kind, out ItemIDs itemId)
    {
        try
        {
            itemId = AllocateItemId(type, owner);
            return true;
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"{nameof(ModItemRegistry)}: {kind} '{type.FullName}': {e.Message}");
            itemId = default;
            return false;
        }
    }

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

            int next = raw == LastAutoItemId ? FirstAutoItemId : raw + 1;
            Mod98Plugin.LogWarning($"'{type.FullName}': item id {raw} is already taken, probing {next}");
            raw = next;
        }

        throw new InvalidOperationException("no free automatic item id left");
    }

    private static bool IsItemIdTaken(int rawId) =>
        Enum.IsDefined((ItemIDs)rawId) ||
        ApiState.Instance.IsItemIdTaken(rawId) ||
        ClaimedItemIds.Contains(rawId);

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
