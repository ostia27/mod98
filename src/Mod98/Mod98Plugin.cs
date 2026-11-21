using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using BepInEx.NET.Common;

namespace Mod98;

[BepInPlugin(PluginGuid, PluginName, Api.Version)]
public sealed class Mod98Plugin : BasePlugin
{
    public const string PluginGuid = "mod98";

    public const string PluginName = "Mod98";

    private static ManualLogSource? log;

    private static readonly List<string> pendingLog = new();

    internal static void LogError(string message) => Write(LogLevel.Error, message);

    internal static void LogWarning(string message) => Write(LogLevel.Warning, message);

    internal static void LogInfo(string message) => Write(LogLevel.Info, message);

    private static void Write(LogLevel level, string message)
    {
        lock (pendingLog)
        {
            if (log is null)
            {
                pendingLog.Add($"[{level}] {message}");
                return;
            }

            log.Log(level, message);
        }
    }

    private static void AttachLog(ManualLogSource source)
    {
        lock (pendingLog)
        {
            log = source;

            foreach (string line in pendingLog)
                source.LogMessage(line);
            pendingLog.Clear();
        }
    }

    public override void Load()
    {
        AttachLog(Log);

        Log.LogInfo($"Mod98 {Api.Version} loaded, game build {ReadGameVersion()}");

        ApplyPatches();

        Api.Events.HookGame();
        Api.Events.GameReady += ZoneRegistry.ApplyWallpapers;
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
}
