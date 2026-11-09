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

    /// <summary>
    /// Runs <paramref name="callback"/> once the game is ready: immediately if <see cref="Events.IsGameReady"/>
    /// is already true, otherwise on the first <see cref="Events.GameReady"/>.
    /// </summary>
    /// <remarks>
    /// The subscription is one-shot, and an exception thrown by the callback is logged instead of propagating,
    /// so calling this never throws into the game loop.
    /// </remarks>
    public static void WhenGameReady(Action callback)
    {
        if (callback is null)
        {
            LogError($"{nameof(WhenGameReady)}: callback is null");
            return;
        }

        if (Events.IsGameReady)
        {
            RunGameReadyCallback(callback);
            return;
        }

        void OnGameReady()
        {
            Events.GameReady -= OnGameReady;
            RunGameReadyCallback(callback);
        }

        Events.GameReady += OnGameReady;
    }

    private static void RunGameReadyCallback(Action callback)
    {
        try
        {
            callback();
        }
        catch (Exception e)
        {
            LogError($"{nameof(WhenGameReady)} callback failed: {e}");
        }
    }

    private static void LogInfo(string message) => Mod98Plugin.LogInfo(message);

    private static void LogWarning(string message) => Mod98Plugin.LogWarning(message);

    private static void LogError(string message) => Mod98Plugin.LogError(message);
}
