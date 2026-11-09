using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using DesktopSurvivors.Managers;

namespace Mod98;

public static partial class Api
{
    /// <summary>Uses OGG files from the calling mod for a zone's explore and combat music.</summary>
    /// <param name="zoneId">Id passed to <see cref="RegisterZone"/> or a vanilla <c>ZoneManager.ZoneIDs</c> name.</param>
    /// <param name="explorePath">Path relative to the calling mod's DLL.</param>
    /// <param name="combatPath">Combat track; null uses <paramref name="explorePath"/>.</param>
    /// <returns>false when the zone id or a file is rejected.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool RegisterZoneMusic(string zoneId, string explorePath, string? combatPath = null) =>
        RegisterZoneMusic(Assembly.GetCallingAssembly(), zoneId, explorePath, combatPath);

    /// <summary>Zone-definition form of <see cref="RegisterZoneMusic(string, string, string?)"/>.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool RegisterZoneMusic(ZoneDefinition zone, string explorePath, string? combatPath = null)
    {
        if (zone is null)
        {
            LogError($"{nameof(RegisterZoneMusic)}: zone is null");
            return false;
        }

        return RegisterZoneMusic(Assembly.GetCallingAssembly(), zone.Id, explorePath, combatPath);
    }

    private static bool RegisterZoneMusic(Assembly owner, string zoneId, string explorePath, string? combatPath)
    {
        try
        {
            if (!ZoneRegistry.TryResolve(zoneId, out ZoneManager.ZoneIDs zone))
            {
                LogError($"{nameof(RegisterZoneMusic)}: zone '{zoneId}' is not a registered zone or a vanilla ZoneIDs name");
                return false;
            }

            string? explore = ResolveMusicPath(owner, explorePath, nameof(RegisterZoneMusic));
            if (explore is null)
                return false;

            string combat = explore;
            if (combatPath is not null)
            {
                string? resolved = ResolveMusicPath(owner, combatPath, nameof(RegisterZoneMusic));
                if (resolved is null)
                    return false;

                combat = resolved;
            }

            MusicRegistry.SetZone(zone, explore, combat);
            LogInfo($"zone '{zoneId}': music set to '{Path.GetFileName(explore)}' and '{Path.GetFileName(combat)}'");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterZoneMusic)}('{zoneId}') failed: {e}");
            return false;
        }
    }

    private static string? ResolveMusicPath(Assembly owner, string relativePath, string caller)
    {
        string? path = ResolveAssetPath(owner, relativePath, caller);
        if (path is null)
            return null;

        if (!string.Equals(Path.GetExtension(path), ".ogg", StringComparison.OrdinalIgnoreCase))
        {
            LogError($"{caller}: '{relativePath}' must be an .ogg file");
            return null;
        }

        return path;
    }
}
