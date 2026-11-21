namespace Mod98;

public static partial class Api
{
    public const string Version = "0.10.0";

    private static ApiState State => ApiState.Instance;

    public static Events Events { get; } = new Events();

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
