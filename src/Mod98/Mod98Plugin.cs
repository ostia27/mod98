using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.NET.Common;
using DesktopSurvivors.Managers;

namespace Mod98;

/// <summary>BepInEx entry point; also owns the log source the rest of the library writes to.</summary>
[BepInPlugin(PluginGuid, PluginName, Api.Version)]
public sealed class Mod98Plugin : BasePlugin
{
    /// <summary>GUID dependent mods reference in <c>[BepInDependency]</c>.</summary>
    public const string PluginGuid = "mod98";

    /// <summary>Name reported to BepInEx.</summary>
    public const string PluginName = "Mod98";

    private const int KillsPerLog = 10;

    private static ManualLogSource? log;

    private int killCount;

    private static readonly List<string> pendingLog = new();

    /// <summary>Shared log source; messages written before <see cref="Load"/> are buffered and flushed there.</summary>
    internal static void LogError(string message) => Write(LogLevel.Error, message);

    /// <summary>Warning-level line.</summary>
    internal static void LogWarning(string message) => Write(LogLevel.Warning, message);

    /// <summary>Info-level line.</summary>
    internal static void LogInfo(string message) => Write(LogLevel.Info, message);

    private static void Write(LogLevel level, string message)
    {
        if (log is not null)
        {
            log.Log(level, message);
            return;
        }

        lock (pendingLog)
            pendingLog.Add($"[{level}] {message}");
    }

    private static void FlushPendingLog()
    {
        lock (pendingLog)
        {
            foreach (string line in pendingLog)
                log?.LogMessage(line);
            pendingLog.Clear();
        }
    }

    /// <summary>Applies the Harmony patches and starts the event feed.</summary>
    public override void Load()
    {
        log = Log;
        FlushPendingLog();

        Log.LogInfo($"Mod98 {Api.Version} loaded, game build {ReadGameVersion()}");

        ApplyPatches();

        Api.Events.HookGame();
        Api.Events.GameReady += ZoneRegistry.ApplyWallpapers;
        EventManager.OnEnemyKilled += OnEnemyKilled;
    }

    private static IEnumerable<Type> PatchTypes()
    {
        try
        {
            return typeof(Mod98Plugin).Assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException e)
        {
            Mod98Plugin.LogError($"patch scan: {e.LoaderExceptions.Length} type(s) could not be loaded");
            return e.Types.Where(type => type is not null)!;
        }
    }

    /// <summary>Patches one patch class at a time so a broken patch cannot take the others with it.</summary>
    private void ApplyPatches()
    {
        int applied = 0;

        foreach (Type type in PatchTypes())
        {
            if (type.GetCustomAttributes(typeof(HarmonyLib.HarmonyPatch), inherit: true).Length == 0)
                continue;

            try
            {
                HarmonyInstance.PatchAll(type);
                applied++;
            }
            catch (Exception e)
            {
                Log.LogError($"patch '{type.Name}' failed, feature disabled: {e.Message}");
            }
        }

        Log.LogInfo($"patches applied: {applied}");
    }

    /// <summary>Reads VERSION from the loaded game assembly; a compiled constant would go stale after an update.</summary>
    private static string ReadGameVersion()
    {
        try
        {
            var field = typeof(DesktopSurvivors.Core.SurvivorGame).GetField("VERSION");
            return field?.GetRawConstantValue() as string ?? "<unknown>";
        }
        catch (Exception)
        {
            return "<unknown>";
        }
    }

    private void OnEnemyKilled()
    {
        killCount++;
        if (killCount % KillsPerLog == 0)
            Log.LogInfo($"kills={killCount}");
    }
}
