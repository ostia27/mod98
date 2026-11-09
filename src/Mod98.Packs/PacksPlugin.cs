using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using BepInEx;
using BepInEx.Logging;
using BepInEx.NET.Common;
using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Core;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Mod98;

namespace Mod98.Packs;

[BepInPlugin(Guid, "Mod98 Packs", "0.1.0")]
[BepInDependency("mod98", "~" + Api.Version)]
public sealed class PacksPlugin : BasePlugin
{
    public const string Guid = "mod98.packs";

    public override void Load()
    {
        PacksLoader.LoadAll(Log);
        Api.Events.GameReady += () => PacksLoader.ApplyTextures(Log);
    }
}

internal static class PacksLoader
{
    private const int CursorIconSize = 32;

    private sealed class PackManifest
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Version { get; set; } = "";
        public Dictionary<string, string>? Sprites { get; set; }
        public Dictionary<string, string>? Sounds { get; set; }
        public List<MusicEntry>? Music { get; set; }
        public List<CursorEntry>? Cursors { get; set; }
    }

    private sealed class MusicEntry
    {
        public string Zone { get; set; } = "";
        public string Explore { get; set; } = "";
        public string Combat { get; set; } = "";
    }

    private sealed class CursorEntry
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public string Icon { get; set; } = "";
        public int OriginX { get; set; } = 10;
        public int OriginY { get; set; } = 6;
        public float MaxHealth { get; set; } = 100f;
        public float Reach { get; set; } = 30f;
        public float Armor { get; set; }
        public string StartingWeapon { get; set; } = "CDLauncher";
    }

    private sealed class PendingSprite
    {
        public string Pack = "";
        public SpriteID Sprite;
        public string Path = "";
    }

    private sealed class PendingSound
    {
        public string Pack = "";
        public SoundID Sound;
        public string Path = "";
    }

    private static readonly List<PendingSprite> pendingSprites = new();
    private static readonly List<PendingSound> pendingSounds = new();

    private static readonly JsonSerializerOptions jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    /// <summary>Atlases Mod98 grows at runtime for mod icons; a pack replacing one would hide every mod icon.</summary>
    private static readonly HashSet<SpriteID> ExtendedAtlases = new()
    {
        SpriteID.Spr_UI_WeaponIcons,
        SpriteID.Spr_UI_PassiveIcons,
        SpriteID.Spr_UI_CursorIcons,
    };

    internal static void LoadAll(ManualLogSource log)
    {
        string root = System.IO.Path.Combine(Paths.PluginPath, "Mod98Packs");
        if (!Directory.Exists(root))
        {
            log.LogInfo($"packs: no folder at {root}");
            return;
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string directory in Directory.GetDirectories(root).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            string manifestPath = System.IO.Path.Combine(directory, "pack.json");
            if (!File.Exists(manifestPath))
                continue;

            try
            {
                string json = File.ReadAllText(manifestPath);
                PackManifest? pack = JsonSerializer.Deserialize<PackManifest>(json, jsonOptions);
                if (pack is null)
                {
                    log.LogError($"packs: {manifestPath}: empty manifest");
                    continue;
                }

                if (string.IsNullOrWhiteSpace(pack.Id))
                {
                    log.LogError($"packs: {manifestPath}: id is empty");
                    continue;
                }

                if (!ids.Add(pack.Id))
                {
                    log.LogError($"packs: duplicate id '{pack.Id}' in {directory}");
                    continue;
                }

                int sprites = LoadSprites(pack, directory, log);
                int sounds = LoadSounds(pack, directory, log);
                int music = LoadMusic(pack, directory, log);
                int cursors = LoadCursors(pack, directory, log);
                log.LogInfo($"packs: '{pack.Id}' {pack.Version}: sprites={sprites}, sounds={sounds}, music={music}, cursors={cursors}");
            }
            catch (JsonException e)
            {
                log.LogError($"packs: {manifestPath}: bad JSON at {DescribeJsonError(e)}: {e.Message}");
            }
            catch (Exception e)
            {
                log.LogError($"packs: {directory}: {e.Message}");
            }
        }
    }

    internal static void ApplyTextures(ManualLogSource log)
    {
        foreach (PendingSprite sprite in pendingSprites)
        {
            try
            {
                Color[]? pixels = Api.LoadPixels(typeof(PacksPlugin).Assembly, sprite.Path, out int width, out int height);
                if (pixels is null)
                {
                    log.LogError($"packs: '{sprite.Pack}' sprite {sprite.Sprite}: PNG did not decode: {sprite.Path}");
                    continue;
                }

                var texture = Api.CreateTexture(pixels, width, height);
                if (texture is null)
                {
                    log.LogError($"packs: '{sprite.Pack}' sprite {sprite.Sprite}: texture could not be created: {sprite.Path}");
                    continue;
                }

                Api.RegisterSprite(sprite.Sprite, texture);
                log.LogInfo($"packs: '{sprite.Pack}' sprite {sprite.Sprite} <- {System.IO.Path.GetFileName(sprite.Path)}");
            }
            catch (Exception e)
            {
                log.LogError($"packs: '{sprite.Pack}' sprite {sprite.Sprite}: {e.Message}");
            }
        }

        pendingSprites.Clear();

        foreach (PendingSound sound in pendingSounds)
        {
            try
            {
                SoundEffect? effect = Api.LoadSound(typeof(PacksPlugin).Assembly, sound.Path);
                if (effect is null)
                {
                    log.LogError($"packs: '{sound.Pack}' sound {sound.Sound}: WAV did not load: {sound.Path}");
                    continue;
                }

                Api.RegisterSound(sound.Sound, effect);
                log.LogInfo($"packs: '{sound.Pack}' sound {sound.Sound} <- {System.IO.Path.GetFileName(sound.Path)}");
            }
            catch (Exception e)
            {
                log.LogError($"packs: '{sound.Pack}' sound {sound.Sound}: {e.Message}");
            }
        }

        pendingSounds.Clear();
    }

    private static int LoadSprites(PackManifest pack, string directory, ManualLogSource log)
    {
        if (pack.Sprites is null)
            return 0;

        int count = 0;
        foreach (KeyValuePair<string, string> entry in pack.Sprites)
        {
            if (!IsEnumName(entry.Key) ||
                !Enum.TryParse<SpriteID>(entry.Key, ignoreCase: true, out SpriteID sprite) ||
                !Enum.IsDefined(typeof(SpriteID), sprite))
            {
                log.LogError($"packs: '{pack.Id}' sprite '{entry.Key}': not a SpriteID name, check the spelling; skipped");
                continue;
            }

            if (ExtendedAtlases.Contains(sprite))
            {
                log.LogError(
                    $"packs: '{pack.Id}' sprite {sprite}: this atlas is extended by Mod98 for custom weapon/passive/cursor icons, " +
                    "so a pack cannot replace it; use another SpriteID; skipped");
                continue;
            }

            try
            {
                string path = ResolveFile(directory, entry.Value, ".png");
                pendingSprites.Add(new PendingSprite { Pack = pack.Id, Sprite = sprite, Path = path });
                count++;
            }
            catch (Exception e)
            {
                log.LogError($"packs: '{pack.Id}' sprite {sprite}: {e.Message}");
            }
        }

        return count;
    }

    private static int LoadSounds(PackManifest pack, string directory, ManualLogSource log)
    {
        if (pack.Sounds is null)
            return 0;

        int count = 0;
        foreach (KeyValuePair<string, string> entry in pack.Sounds)
        {
            if (!IsEnumName(entry.Key) ||
                !Enum.TryParse<SoundID>(entry.Key, ignoreCase: true, out SoundID sound) ||
                !Enum.IsDefined(typeof(SoundID), sound))
            {
                log.LogError($"packs: '{pack.Id}' sound '{entry.Key}': not a SoundID name, check the spelling; skipped");
                continue;
            }

            try
            {
                string path = ResolveFile(directory, entry.Value, ".wav");
                pendingSounds.Add(new PendingSound { Pack = pack.Id, Sound = sound, Path = path });
                count++;
            }
            catch (Exception e)
            {
                log.LogError($"packs: '{pack.Id}' sound {sound}: {e.Message}");
            }
        }

        return count;
    }

    private static int LoadMusic(PackManifest pack, string directory, ManualLogSource log)
    {
        if (pack.Music is null)
            return 0;

        int count = 0;
        foreach (MusicEntry entry in pack.Music)
        {
            try
            {
                string explore = ResolveFile(directory, entry.Explore, ".ogg");
                string combat = string.IsNullOrWhiteSpace(entry.Combat)
                    ? explore
                    : ResolveFile(directory, entry.Combat, ".ogg");

                if (Api.RegisterZoneMusic(entry.Zone, explore, combat))
                    count++;
            }
            catch (Exception e)
            {
                log.LogError($"packs: '{pack.Id}' music {entry.Zone}: {e.Message}");
            }
        }

        return count;
    }

    private static int LoadCursors(PackManifest pack, string directory, ManualLogSource log)
    {
        if (pack.Cursors is null)
            return 0;

        int count = 0;
        foreach (CursorEntry entry in pack.Cursors)
        {
            try
            {
                if (!ValidateCursor(pack.Id, entry, log))
                    continue;

                string icon = ResolveFile(directory, entry.Icon, ".png");
                Color[]? pixels = Api.LoadPixels(typeof(PacksPlugin).Assembly, icon, out int width, out int height);
                if (pixels is null)
                {
                    log.LogError($"packs: '{pack.Id}' cursor '{entry.Title}': icon did not decode: {entry.Icon}; skipped");
                    continue;
                }

                if (width != CursorIconSize || height != CursorIconSize)
                {
                    log.LogError(
                        $"packs: '{pack.Id}' cursor '{entry.Title}': icon must be {CursorIconSize}x{CursorIconSize}, " +
                        $"got {width}x{height}; skipped");
                    continue;
                }

                if (!TryResolveStartingWeapon(entry.StartingWeapon, out ItemIDs weapon))
                {
                    log.LogWarning(
                        $"packs: '{pack.Id}' cursor '{entry.Title}': startingWeapon '{entry.StartingWeapon}' is neither a vanilla " +
                        $"ItemIDs value nor a registered weapon, using {ItemIDs.CDLauncher}");
                    weapon = ItemIDs.CDLauncher;
                }

                var cursor = new CursorDefinition
                {
                    Title = entry.Title,
                    BonusDescription = entry.Description,
                    Stats = new PlayerStats
                    {
                        maxHealth = entry.MaxHealth,
                        reach = entry.Reach,
                        armor = entry.Armor,
                    },
                    StartingWeapon = weapon,
                    Pixels = pixels,
                    OriginX = entry.OriginX,
                    OriginY = entry.OriginY,
                };

                if (Api.RegisterCursor(cursor))
                    count++;
            }
            catch (Exception e)
            {
                log.LogError($"packs: '{pack.Id}' cursor {entry.Title}: {e.Message}");
            }
        }

        return count;
    }

    private static bool ValidateCursor(string pack, CursorEntry entry, ManualLogSource log)
    {
        // "!(x > 0)" and "!(x >= 0)" reject NaN as well.
        if (!(entry.MaxHealth > 0f))
        {
            log.LogError($"packs: '{pack}' cursor '{entry.Title}': MaxHealth must be greater than 0, got {entry.MaxHealth}; skipped");
            return false;
        }

        if (!(entry.Reach >= 0f))
        {
            log.LogError($"packs: '{pack}' cursor '{entry.Title}': Reach must be 0 or greater, got {entry.Reach}; skipped");
            return false;
        }

        if (entry.OriginX < 0 || entry.OriginX >= CursorIconSize)
        {
            log.LogError($"packs: '{pack}' cursor '{entry.Title}': OriginX must be 0..{CursorIconSize - 1}, got {entry.OriginX}; skipped");
            return false;
        }

        if (entry.OriginY < 0 || entry.OriginY >= CursorIconSize)
        {
            log.LogError($"packs: '{pack}' cursor '{entry.Title}': OriginY must be 0..{CursorIconSize - 1}, got {entry.OriginY}; skipped");
            return false;
        }

        return true;
    }

    /// <summary>
    /// Resolves a manifest startingWeapon: a vanilla ItemIDs name first, then a weapon registered with Mod98.
    /// Numeric strings reach the API lookup too, so a registered custom id is accepted.
    /// </summary>
    private static bool TryResolveStartingWeapon(string? name, out ItemIDs weapon)
    {
        if (!string.IsNullOrWhiteSpace(name) &&
            Enum.TryParse(name, ignoreCase: true, out weapon) &&
            Enum.IsDefined(typeof(ItemIDs), weapon))
        {
            return true;
        }

        return Api.TryGetWeaponItemId(name ?? "", out weapon);
    }

    /// <summary>Rejects blank and all-digit names; a number is never a SpriteID or SoundID name.</summary>
    private static bool IsEnumName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && !name.Trim().All(char.IsDigit);

    /// <summary>STJ reports 0-based line and byte position; log them 1-based as editors count them.</summary>
    private static string DescribeJsonError(JsonException e)
    {
        string path = string.IsNullOrEmpty(e.Path) ? "$" : e.Path;

        return e.LineNumber is long line && e.BytePositionInLine is long column
            ? $"line {line + 1}, column {column + 1} (path {path})"
            : $"an unknown line (path {path})";
    }

    private static string ResolveFile(string directory, string relative, string extension)
    {
        if (string.IsNullOrWhiteSpace(relative))
            throw new InvalidOperationException("empty file path");

        string root = System.IO.Path.GetFullPath(directory);
        string full = System.IO.Path.GetFullPath(System.IO.Path.Combine(root, relative));
        string prefix = root.TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;

        if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"path escapes the pack folder: {relative}");

        if (!string.Equals(System.IO.Path.GetExtension(full), extension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"expected {extension}: {relative}");

        if (!File.Exists(full))
            throw new FileNotFoundException($"file not found: {relative}");

        return full;
    }
}
