using DesktopSurvivors.Behaviors.Player;

namespace Mod98;

public readonly struct GameState
{
    public Player? Player { get; init; }

    public bool RoundRunning { get; init; }

    public float Health { get; init; }

    public float MaxHealth { get; init; }

    public int Currency { get; init; }

    public bool HasPlayer => Player is not null;
}
