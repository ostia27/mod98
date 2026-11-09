using System;
using System.Collections.Generic;
using DesktopSurvivors.Managers;

namespace Mod98;

/// <summary>Custom OGG tracks per zone.</summary>
internal static class MusicRegistry
{
    private sealed class ZoneTracks
    {
        public string Explore = "";
        public string Combat = "";
    }

    private static readonly Dictionary<ZoneManager.ZoneIDs, ZoneTracks> zones = new();

    internal static void SetZone(ZoneManager.ZoneIDs zone, string explore, string combat) =>
        zones[zone] = new ZoneTracks { Explore = explore, Combat = combat };

    /// <summary>Maps a vanilla music path to a registered track for the current zone.</summary>
    internal static bool TryResolve(string path, ZoneManager.ZoneIDs zone, out string replacement)
    {
        replacement = path;

        if (!path.StartsWith("Content/Music/", StringComparison.Ordinal))
            return false;

        if (!zones.TryGetValue(zone, out ZoneTracks? tracks))
            return false;

        replacement = path.Contains("_Combat", StringComparison.Ordinal)
            ? tracks.Combat
            : tracks.Explore;
        return true;
    }
}
