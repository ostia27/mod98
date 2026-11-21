using System;
using System.Collections.Generic;
using DesktopSurvivors.Managers;

namespace Mod98;

internal static class MusicRegistry
{
    private readonly record struct ZoneTracks(string Explore, string Combat);

    private static readonly Dictionary<ZoneManager.ZoneIDs, ZoneTracks> zones = new();

    internal static void SetZone(ZoneManager.ZoneIDs zone, string explore, string combat) =>
        zones[zone] = new ZoneTracks(explore, combat);

    internal static bool TryResolve(string path, ZoneManager.ZoneIDs zone, out string replacement)
    {
        replacement = path;

        if (!path.StartsWith("Content/Music/", StringComparison.Ordinal))
            return false;

        if (!zones.TryGetValue(zone, out ZoneTracks tracks))
            return false;

        replacement = path.Contains("_Combat", StringComparison.Ordinal)
            ? tracks.Combat
            : tracks.Explore;
        return true;
    }
}
