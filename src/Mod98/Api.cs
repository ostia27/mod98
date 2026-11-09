namespace Mod98;

/// <summary>Public entry point for mods: content registration, asset overrides, events, game state.</summary>
/// <remarks>Public calls catch exceptions and report failure as <c>false</c>, <c>-1</c>, <c>null</c> or <c>""</c>.</remarks>
public static partial class Api
{
    /// <summary>API version, also reported to BepInEx in <see cref="BepInEx.BepInPlugin"/>.</summary>
    public const string Version = "0.10.0";

    private static ApiState State => ApiState.Instance;

    /// <summary>Events the game publishes to mods; subscribe at any time.</summary>
    public static Events Events { get; } = new Events();

    private static void LogInfo(string message) => Mod98Plugin.LogInfo(message);

    private static void LogWarning(string message) => Mod98Plugin.LogWarning(message);

    private static void LogError(string message) => Mod98Plugin.LogError(message);
}
