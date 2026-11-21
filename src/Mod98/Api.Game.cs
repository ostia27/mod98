using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;

using BepInEx.NET.Common;
using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Managers;

namespace Mod98;

public static partial class Api
{
    private static string? dataDirectory;

    public static Player? Player => TryGetPlayer(out Player? player) ? player : null;

    public static bool TryGetPlayer([NotNullWhen(true)] out Player? player)
    {
        try
        {
            player = GameManager.Player;
            return player is not null;
        }
        catch (Exception e)
        {
            LogError($"{nameof(TryGetPlayer)}: {e.Message}");
            player = null;
            return false;
        }
    }

    public static bool IsRoundRunning
    {
        get
        {
            try
            {
                return GameManager.RoundRunning;
            }
            catch (Exception e)
            {
                LogError($"{nameof(IsRoundRunning)}: {e.Message}");
                return false;
            }
        }
    }

    public static bool IsModLoaded(string guid)
    {
        try
        {
            return !string.IsNullOrEmpty(guid) && NetChainloader.Instance?.Plugins.ContainsKey(guid) == true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(IsModLoaded)}('{guid}') failed: {e}");
            return false;
        }
    }

    public static bool TryGetState(out GameState state)
    {
        try
        {
            Player? player = GameManager.Player;

            state = new GameState
            {
                Player = player,
                RoundRunning = GameManager.RoundRunning,
                Health = player is null ? 0f : GameManager.GetPlayerHealth(),
                MaxHealth = player is null ? 0f : GameManager.GetPlayerStats().GetMaxHealth(),
                Currency = (int)MathF.Round(GameManager.GetCurrency()),
            };

            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(TryGetState)}: {e.Message}");
            state = default;
            return false;
        }
    }

    public static float Health
    {
        get
        {
            try
            {
                return GameManager.Player is null ? 0f : GameManager.GetPlayerHealth();
            }
            catch (Exception e)
            {
                LogError($"{nameof(Health)}: {e.Message}");
                return 0f;
            }
        }
    }

    public static float MaxHealth
    {
        get
        {
            try
            {
                return GameManager.Player is null ? 0f : GameManager.GetPlayerStats().GetMaxHealth();
            }
            catch (Exception e)
            {
                LogError($"{nameof(MaxHealth)}: {e.Message}");
                return 0f;
            }
        }
    }

    public static void Heal(float amount)
    {
        try
        {
            if (GameManager.Player is null)
            {
                LogError($"{nameof(Heal)}: no run is running");
                return;
            }

            GameManager.AddHealth(amount);
        }
        catch (Exception e)
        {
            LogError($"{nameof(Heal)}({amount}) failed: {e}");
        }
    }

    public static void Damage(float amount)
    {
        try
        {
            if (GameManager.Player is null)
            {
                LogError($"{nameof(Damage)}: no run is running");
                return;
            }

            GameManager.LoseHealth(amount);
        }
        catch (Exception e)
        {
            LogError($"{nameof(Damage)}({amount}) failed: {e}");
        }
    }

    public static int Currency
    {
        get
        {
            try
            {
                return (int)MathF.Round(GameManager.GetCurrency());
            }
            catch (Exception e)
            {
                LogError($"{nameof(Currency)}: {e.Message}");
                return 0;
            }
        }
    }

    public static void AddCurrency(int amount)
    {
        try
        {
            GameManager.AddCurrency(amount);
        }
        catch (Exception e)
        {
            LogError($"{nameof(AddCurrency)}({amount}) failed: {e}");
        }
    }

    public static string DataDirectory
    {
        get
        {
            if (dataDirectory is not null)
                return dataDirectory;

            try
            {
                string path = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Desktop Survivors 98",
                    "Modding");
                Directory.CreateDirectory(path);
                dataDirectory = path;
                return path;
            }
            catch (Exception e)
            {
                LogError($"{nameof(DataDirectory)} failed: {e}");
                return "";
            }
        }
    }
}
