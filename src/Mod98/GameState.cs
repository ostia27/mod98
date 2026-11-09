using DesktopSurvivors.Behaviors.Player;

namespace Mod98;

/// <summary>Consistent snapshot of the player and run state, read in one pass.</summary>
public readonly struct GameState
{
    /// <summary>Current player, or null before the game creates it.</summary>
    public Player? Player { get; init; }

    /// <summary>True while a round is running.</summary>
    public bool RoundRunning { get; init; }

    /// <summary>Current health, 0 without a player.</summary>
    public float Health { get; init; }

    /// <summary>Maximum health, 0 without a player.</summary>
    public float MaxHealth { get; init; }

    /// <summary>Currency rounded to the nearest unit.</summary>
    public int Currency { get; init; }

    /// <summary>True when <see cref="Player"/> exists.</summary>
    public bool HasPlayer => Player is not null;
}
