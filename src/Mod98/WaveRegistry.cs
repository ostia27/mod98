using System;
using System.Collections.Generic;
using DesktopSurvivors.Core;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Managers;

namespace Mod98;

/// <summary>Wave table behind <see cref="Api.RegisterWave"/>: validated waves grouped by the zone they belong to.</summary>
internal static class WaveRegistry
{
    private static readonly HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Waves without a <see cref="WaveDefinition.ZoneId"/>, used by every zone.</summary>
    private static readonly List<WaveData> everyZone = new();

    private static readonly Dictionary<ZoneManager.ZoneIDs, List<WaveData>> byZone = new();

    /// <summary>Validates the definition and files it under its zone; the wave outlives the call unchanged.</summary>
    internal static bool TryRegister(WaveDefinition? wave, out string error)
    {
        error = "";

        if (wave is null)
        {
            error = "wave is null";
            return false;
        }

        if (string.IsNullOrWhiteSpace(wave.Id))
        {
            error = "Id is empty";
            return false;
        }

        if (ids.Contains(wave.Id))
        {
            error = $"wave '{wave.Id}' is already registered";
            return false;
        }

        if (wave.EnemyPool is null)
        {
            error = $"wave '{wave.Id}': EnemyPool is null";
            return false;
        }

        List<EnemyTypes> pool = FilterEnemies(wave.EnemyPool);
        if (pool.Count == 0)
        {
            error = $"wave '{wave.Id}': EnemyPool contains no valid EnemyTypes value";
            return false;
        }

        if (!(wave.SpawnRate > 0f))
        {
            error = $"wave '{wave.Id}': SpawnRate must be positive";
            return false;
        }

        if (wave.MinAmount < 1)
        {
            error = $"wave '{wave.Id}': MinAmount must be at least 1";
            return false;
        }

        if (pool.Count < wave.EnemyPool.Count)
            Mod98Plugin.LogWarning($"wave '{wave.Id}': dropped {wave.EnemyPool.Count - pool.Count} unsupported or duplicate EnemyPool entries");

        var data = new WaveData
        {
            EnemyPool = pool,
            SpawnRate = wave.SpawnRate,
            MinAmount = wave.MinAmount,
        };

        if (string.IsNullOrWhiteSpace(wave.ZoneId))
        {
            everyZone.Add(data);
        }
        else
        {
            if (!TryResolveZone(wave.ZoneId, out ZoneManager.ZoneIDs zone))
            {
                error = $"wave '{wave.Id}': ZoneId '{wave.ZoneId}' is neither a registered zone id nor a vanilla ZoneManager.ZoneIDs name";
                return false;
            }

            if (!byZone.TryGetValue(zone, out List<WaveData>? waves))
                byZone[zone] = waves = new List<WaveData>();

            waves.Add(data);
        }

        ids.Add(wave.Id);
        return true;
    }

    /// <summary>Picks a registered wave for <paramref name="zone"/>; false leaves the wave the game generated alone.</summary>
    internal static bool TryPick(ZoneManager.ZoneIDs zone, out WaveData wave)
    {
        int shared = everyZone.Count;
        List<WaveData>? zoned = byZone.TryGetValue(zone, out List<WaveData>? waves) ? waves : null;
        int total = shared + (zoned?.Count ?? 0);

        if (total == 0)
        {
            wave = default;
            return false;
        }

        // The game only reads WaveData.EnemyPool, so the registered list is handed out as is.
        int index = RandomManager.Range(total);
        wave = index < shared ? everyZone[index] : zoned![index - shared];
        return true;
    }

    /// <summary>Zone a mod zone id was given, else a vanilla zone name; case is ignored either way.</summary>
    private static bool TryResolveZone(string zoneId, out ZoneManager.ZoneIDs zone)
    {
        if (ZoneRegistry.TryGetZoneId(zoneId, out zone))
            return true;

        return Enum.TryParse(zoneId, ignoreCase: true, out zone)
            && Enum.IsDefined(typeof(ZoneManager.ZoneIDs), zone);
    }

    private static List<EnemyTypes> FilterEnemies(IReadOnlyList<EnemyTypes> enemies)
    {
        var result = new List<EnemyTypes>(enemies.Count);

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
}
