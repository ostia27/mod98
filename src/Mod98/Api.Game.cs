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

    /// <summary>Current player; null until the game creates it in <c>LoadContent</c>.</summary>
    public static Player? Player => TryGetPlayer(out Player? player) ? player : null;

    /// <summary>Reads the current player; false when no player exists or the game call throws.</summary>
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

    /// <summary>True while a round is running.</summary>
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

    /// <summary>True if BepInEx loaded a plugin with this GUID.</summary>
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

    /// <summary>Reads the player, run flag, health and currency in one pass; false if a game call throws.</summary>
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

    /// <summary>Current health of the player, 0 outside a run.</summary>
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

    /// <summary>Maximum health of the player, 0 outside a run.</summary>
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

    /// <summary>Heals the player through <c>GameManager.AddHealth</c>, so the game clamps at the maximum and reports the change.</summary>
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

    /// <summary>Damages the player through <c>GameManager.LoseHealth</c>, so the game keeps its death handling.</summary>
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

    /// <summary>Currency the player holds, rounded to the nearest unit.</summary>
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

    /// <summary>Adds currency through <c>GameManager.AddCurrency</c>, which also counts the run income and refreshes the HUD.</summary>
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

    /// <summary>Folder under the game's app data that mods can write to, created on first access.</summary>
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
