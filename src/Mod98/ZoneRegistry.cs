using System;
using System.Collections.Generic;
using System.Reflection;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.Core;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Core;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

internal static class ZoneRegistry
{
    internal const int FirstZoneId = 100;

    private static readonly Dictionary<string, ZoneManager.ZoneIDs> zoneIdsById = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<ZoneManager.ZoneIDs, ZoneManager.ZoneIDs> artZones = new();
    private static readonly Dictionary<ZoneManager.ZoneIDs, int> iconSlots = new();
    private static readonly Dictionary<ZoneManager.ZoneIDs, List<EnemyTypes>> extraEnemies = new();
    private static readonly List<ZoneManager.ZoneIDs> customZones = new();
    private static readonly HashSet<ZoneManager.ZoneIDs> customSet = new();

    private static int nextZoneId = FirstZoneId;

    internal static bool TryRegister(ZoneDefinition? zone, Assembly? owner, out string error)
    {
        error = "";

        if (zone is null)
        {
            error = "zone is null";
            return false;
        }

        if (string.IsNullOrWhiteSpace(zone.Id))
        {
            error = "Id is empty";
            return false;
        }

        if (zoneIdsById.ContainsKey(zone.Id))
        {
            error = $"zone '{zone.Id}' is already registered";
            return false;
        }

        if (string.IsNullOrWhiteSpace(zone.Title))
        {
            error = $"zone '{zone.Id}': Title is empty";
            return false;
        }

        if (zone.SecondsPerRoom <= 0)
        {
            error = $"zone '{zone.Id}': SecondsPerRoom must be positive";
            return false;
        }

        if (!Enum.IsDefined(typeof(MusicPlayer.MusicID), zone.Music))
        {
            error = $"zone '{zone.Id}': Music is not a vanilla MusicID";
            return false;
        }

        if (!HasZoneArt(zone.ArtZone))
        {
            error = $"zone '{zone.Id}': ArtZone must be Grove, Hollow, Dunes, Prison, Undercroft or Bastion";
            return false;
        }

        if (!HasBossCharacter(zone.Boss))
        {
            error = $"zone '{zone.Id}': Boss must be Milo, Dusty, Tatter, Tap or MisterChannel";
            return false;
        }

        List<EnemyTypes> enemies = EnemyRegistry.FilterValid(zone.EnemyTypes);
        if (enemies.Count == 0)
        {
            error = $"zone '{zone.Id}': EnemyTypes contains no valid EnemyTypes value";
            return false;
        }

        if (!TryResolveIcon(zone, owner, out Color[]? iconPixels, out error))
            return false;

        int iconSlot = -1;
        if (iconPixels is not null)
        {
            iconSlot = IconAtlas.Register(SpriteID.Spr_UI_ZoneIcons, iconPixels, IconAtlas.ZoneCell, IconAtlas.ZoneCell);
            if (iconSlot < 0)
            {
                error = $"zone '{zone.Id}': zone icon atlas was already built, register zones during Load()";
                return false;
            }
        }

        var zoneID = (ZoneManager.ZoneIDs)nextZoneId;

        var data = new ZoneData
        {
            zoneTitle = zone.Title,
            zoneDescription = zone.Description ?? "",
            secondsPerRoom = zone.SecondsPerRoom,
            enemyTypes = enemies,
            zoneID = zoneID,
            zoneCharacterID = zone.Boss,
            zoneMusicID = zone.Music,
        };

        ZoneManager.Instance.AllZoneData[zoneID] = data;

        nextZoneId++;
        zoneIdsById[zone.Id] = zoneID;
        customZones.Add(zoneID);
        customSet.Add(zoneID);
        artZones[zoneID] = zone.ArtZone;
        if (iconSlot >= 0)
        {
            iconSlots[zoneID] = iconSlot;
            zone.Pixels = iconPixels;
        }

        zone.ZoneID = zoneID;

        ApplyWallpapers();
        ApplyZoneEnemies(ZoneManager.Instance);
        return true;
    }

    internal static bool TryAddEnemy(ZoneManager.ZoneIDs zone, EnemyTypes enemyType, out string error)
    {
        error = "";

        if (!Enum.IsDefined(typeof(ZoneManager.ZoneIDs), zone) && !customSet.Contains(zone))
        {
            error = $"zone '{zone}' is neither a vanilla ZoneIDs value nor a registered custom zone";
            return false;
        }

        if (!Enum.IsDefined(typeof(EnemyTypes), enemyType) && !EnemyRegistry.IsRegistered(enemyType))
        {
            error = $"enemyType '{enemyType}' is neither a vanilla EnemyTypes value nor a registered custom enemy";
            return false;
        }

        if (!extraEnemies.TryGetValue(zone, out List<EnemyTypes>? list))
            extraEnemies[zone] = list = new List<EnemyTypes>();

        if (!list.Contains(enemyType))
            list.Add(enemyType);

        ApplyZoneEnemies(ZoneManager.Instance);
        return true;
    }

    internal static void ApplyZoneEnemies(ZoneManager? manager)
    {
        if (manager?.AllZoneData is null || extraEnemies.Count == 0)
            return;

        foreach (KeyValuePair<ZoneManager.ZoneIDs, List<EnemyTypes>> entry in extraEnemies)
        {
            if (!manager.AllZoneData.TryGetValue(entry.Key, out ZoneData? data) || data?.enemyTypes is null)
                continue;

            foreach (EnemyTypes enemy in entry.Value)
            {
                if (!data.enemyTypes.Contains(enemy))
                    data.enemyTypes.Add(enemy);
            }
        }
    }

    internal static IReadOnlyList<ZoneManager.ZoneIDs> CustomZones => customZones;

    internal static bool IsCustom(ZoneManager.ZoneIDs zoneID) => customSet.Contains(zoneID);

    internal static bool TryGetIconSlot(ZoneManager.ZoneIDs zoneID, out int slot) =>
        iconSlots.TryGetValue(zoneID, out slot);

    internal static bool TryGetZoneId(string id, out ZoneManager.ZoneIDs zoneID) =>
        zoneIdsById.TryGetValue(id, out zoneID);

    internal static bool TryResolve(string id, out ZoneManager.ZoneIDs zoneID)
    {
        if (TryGetZoneId(id, out zoneID))
            return true;

        return Enum.TryParse(id, ignoreCase: true, out zoneID)
            && Enum.IsDefined(typeof(ZoneManager.ZoneIDs), zoneID);
    }

    internal static ZoneManager.ZoneIDs ArtZoneOf(ZoneManager.ZoneIDs zoneID) =>
        artZones.TryGetValue(zoneID, out ZoneManager.ZoneIDs artZone) ? artZone : zoneID;

    internal static void ApplyWallpapers()
    {
        try
        {
            if (artZones.Count == 0)
                return;

            Dictionary<ZoneManager.ZoneIDs, Texture2D> wallpapers = WallpaperManager.Instance._dungeonWallpapers;
            if (wallpapers is null)
                return;

            foreach (KeyValuePair<ZoneManager.ZoneIDs, ZoneManager.ZoneIDs> zone in artZones)
            {
                if (wallpapers.ContainsKey(zone.Key))
                    continue;

                if (wallpapers.TryGetValue(zone.Value, out Texture2D? texture) && texture is not null)
                    wallpapers[zone.Key] = texture;
            }
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"zone wallpaper mapping failed: {e.Message}");
        }
    }

    private static bool TryResolveIcon(ZoneDefinition zone, Assembly? owner, out Color[]? pixels, out string error)
    {
        pixels = null;
        error = "";

        bool hasTexture = !string.IsNullOrWhiteSpace(zone.Texture);
        if (!hasTexture && zone.Pixels is null)
            return true;

        if (hasTexture && zone.Pixels is not null)
        {
            error = $"zone '{zone.Id}': Pixels and Texture are both set, use one";
            return false;
        }

        int cell = IconAtlas.ZoneCell;

        if (!hasTexture)
        {
            if (zone.Pixels!.LongLength != (long)cell * cell)
            {
                error = $"zone '{zone.Id}': {zone.Pixels.LongLength} pixels given, {cell}x{cell} expected";
                return false;
            }

            pixels = zone.Pixels;
            return true;
        }

        if (owner is null)
        {
            error = $"zone '{zone.Id}': Texture needs the owning mod assembly, use {nameof(Api.RegisterZone)}(owner, zone)";
            return false;
        }

        string path = Api.EnsureExtension(zone.Texture!, ".png");
        Color[]? loaded = Api.LoadPixels(owner, path, out int width, out int height);
        if (loaded is null)
        {
            error = $"zone '{zone.Id}': texture '{path}' could not be loaded";
            return false;
        }

        if (width != cell || height != cell)
        {
            error = $"zone '{zone.Id}': texture '{path}' is {width}x{height}, {cell}x{cell} expected";
            return false;
        }

        pixels = loaded;
        return true;
    }

    private static bool HasZoneArt(ZoneManager.ZoneIDs zoneID) =>
        zoneID is ZoneManager.ZoneIDs.Grove
            or ZoneManager.ZoneIDs.Hollow
            or ZoneManager.ZoneIDs.Dunes
            or ZoneManager.ZoneIDs.Prison
            or ZoneManager.ZoneIDs.Undercroft
            or ZoneManager.ZoneIDs.Bastion;

    private static bool HasBossCharacter(ZoneCharacter.CharacterID character) =>
        character is ZoneCharacter.CharacterID.Milo
            or ZoneCharacter.CharacterID.Dusty
            or ZoneCharacter.CharacterID.Tatter
            or ZoneCharacter.CharacterID.Tap
            or ZoneCharacter.CharacterID.MisterChannel;
}
