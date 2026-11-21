using System;
using System.Collections.Generic;
using DesktopSurvivors.Core;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Managers;

namespace Mod98;

internal static class WaveRegistry
{
    private static readonly HashSet<string> ids = new(StringComparer.OrdinalIgnoreCase);

    private static readonly List<WaveData> everyZone = new();

    private static readonly Dictionary<ZoneManager.ZoneIDs, List<WaveData>> byZone = new();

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

        List<EnemyTypes> pool = EnemyRegistry.FilterValid(wave.EnemyPool);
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
            if (!ZoneRegistry.TryResolve(wave.ZoneId, out ZoneManager.ZoneIDs zone))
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

        int index = RandomManager.Range(total);
        wave = index < shared ? everyZone[index] : zoned![index - shared];
        return true;
    }
}
