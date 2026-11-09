using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Core;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>Zone table, zone art remapping and wallpaper seeding; <see cref="Api.RegisterZone"/> delegates here.</summary>
internal static class ZoneRegistry
{
    /// <summary>First enum value handed out to mods, chosen above every vanilla zone.</summary>
    internal const int FirstZoneId = 100;

    private static readonly Dictionary<string, ZoneManager.ZoneIDs> zoneIdsById = new(StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<ZoneManager.ZoneIDs, ZoneManager.ZoneIDs> artZones = new();
    private static readonly List<ZoneManager.ZoneIDs> customZones = new();
    private static readonly HashSet<ZoneManager.ZoneIDs> customSet = new();

    private static int nextZoneId = FirstZoneId;

    /// <summary>Adds the zone to <c>ZoneManager.AllZoneData</c> under a fresh enum value.</summary>
    internal static bool TryRegister(ZoneDefinition? zone, out string error)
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

        List<EnemyTypes> enemies = FilterEnemies(zone.EnemyTypes);
        if (enemies.Count == 0)
        {
            error = $"zone '{zone.Id}': EnemyTypes contains no valid EnemyTypes value";
            return false;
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
        zone.ZoneID = zoneID;

        ApplyWallpapers();
        return true;
    }

    /// <summary>Zones registered by mods, in registration order.</summary>
    internal static IReadOnlyList<ZoneManager.ZoneIDs> CustomZones => customZones;

    /// <summary>True for a zone id handed out by <see cref="Api.RegisterZone"/>, that is, an id present in the registry.</summary>
    internal static bool IsCustom(ZoneManager.ZoneIDs zoneID) => customSet.Contains(zoneID);

    /// <summary>Zone value a <see cref="Api.RegisterZone"/> id was assigned to; case is ignored.</summary>
    internal static bool TryGetZoneId(string id, out ZoneManager.ZoneIDs zoneID) =>
        zoneIdsById.TryGetValue(id, out zoneID);

    /// <summary>Resolves a registered zone id or a vanilla <c>ZoneIDs</c> name.</summary>
    internal static bool TryResolve(string id, out ZoneManager.ZoneIDs zoneID)
    {
        if (TryGetZoneId(id, out zoneID))
            return true;

        return Enum.TryParse(id, ignoreCase: true, out zoneID)
            && Enum.IsDefined(typeof(ZoneManager.ZoneIDs), zoneID);
    }

    /// <summary>Zone whose art a mod zone reuses, or <paramref name="zoneID"/> itself for vanilla zones.</summary>
    internal static ZoneManager.ZoneIDs ArtZoneOf(ZoneManager.ZoneIDs zoneID) =>
        artZones.TryGetValue(zoneID, out ZoneManager.ZoneIDs artZone) ? artZone : zoneID;

    /// <summary>
    /// Points <c>WallpaperManager._dungeonWallpapers</c> at the art zone's texture; the dictionary lookup in
    /// <c>UpdateDungeonWallpaper</c> and <c>SetWallpaper</c> throws for a zone that was never added.
    /// </summary>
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

    private static List<EnemyTypes> FilterEnemies(List<EnemyTypes>? enemies)
    {
        var result = new List<EnemyTypes>();
        if (enemies is null)
            return result;

        foreach (EnemyTypes type in enemies)
        {
            if (!Enum.IsDefined(typeof(EnemyTypes), type) && !EnemyRegistry.IsRegistered(type))
                continue;

            if (result.Contains(type))
                continue;

            result.Add(type);
        }

        return result;
    }

    private static bool HasZoneArt(ZoneManager.ZoneIDs zoneID) =>
        zoneID is ZoneManager.ZoneIDs.Grove
            or ZoneManager.ZoneIDs.Hollow
            or ZoneManager.ZoneIDs.Dunes
            or ZoneManager.ZoneIDs.Prison
            or ZoneManager.ZoneIDs.Undercroft
            or ZoneManager.ZoneIDs.Bastion;

    /// <summary>Toot only exists next to Tap and Swordy has no idle sprite, so neither can stand in a boss room alone.</summary>
    private static bool HasBossCharacter(ZoneCharacter.CharacterID character) =>
        character is ZoneCharacter.CharacterID.Milo
            or ZoneCharacter.CharacterID.Dusty
            or ZoneCharacter.CharacterID.Tatter
            or ZoneCharacter.CharacterID.Tap
            or ZoneCharacter.CharacterID.MisterChannel;
}
