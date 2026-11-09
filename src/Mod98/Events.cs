using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Managers;

namespace Mod98;

/// <summary>Subscribers of one event, dispatched from a cached array.</summary>
internal sealed class ManagedEvent<T> where T : Delegate
{
    private const int FailuresBeforeDisable = 5;

    private readonly string name;
    private readonly List<T> handlers = new();
    private readonly Dictionary<T, int> failures = new();

    private T[]? snapshot;

    internal ManagedEvent(string name) => this.name = name;

    internal bool HasHandlers => handlers.Count > 0;

    internal void Add(T handler)
    {
        handlers.Add(handler);
        snapshot = null;
    }

    internal bool Remove(T handler)
    {
        if (!handlers.Remove(handler))
            return false;

        failures.Remove(handler);
        snapshot = null;
        return true;
    }

    /// <summary>Runs every handler; a handler that throws is logged and dropped after 5 consecutive failures.</summary>
    internal void Raise(Action<T> invoke)
    {
        if (!HasHandlers)
            return;

        T[] cached = snapshot ?? (snapshot = handlers.ToArray());
        foreach (T handler in cached)
        {
            try
            {
                invoke(handler);
                failures.Remove(handler);
            }
            catch (Exception e)
            {
                Fail(handler, e);
            }
        }
    }

    /// <summary>Argument-carrying overload; the static lambda needs no closure for the payload.</summary>
    internal void Raise<TArg>(TArg arg, Action<T, TArg> invoke)
    {
        if (!HasHandlers)
            return;

        T[] cached = snapshot ?? (snapshot = handlers.ToArray());
        foreach (T handler in cached)
        {
            try
            {
                invoke(handler, arg);
                failures.Remove(handler);
            }
            catch (Exception e)
            {
                Fail(handler, e);
            }
        }
    }

    private void Fail(T handler, Exception e)
    {
        int count = failures.TryGetValue(handler, out int previous) ? previous + 1 : 1;
        failures[handler] = count;

        Mod98Plugin.LogError(
            $"event {name}: {Describe(handler)} threw ({count}/{FailuresBeforeDisable}): {e.Message}");

        if (count >= FailuresBeforeDisable)
            Disable(handler);
    }

    private void Disable(T handler)
    {
        failures.Remove(handler);
        Remove(handler);
        Mod98Plugin.LogError(
            $"event {name}: {Describe(handler)} disabled after {FailuresBeforeDisable} consecutive failures");
    }

    private static string Describe(T handler) =>
        handler.Method.DeclaringType is null
            ? handler.Method.Name
            : $"{handler.Method.DeclaringType.FullName}.{handler.Method.Name}";
}

/// <summary>Game events re-published to mods.</summary>
/// <remarks>
/// Handlers run synchronously on the game thread, each in its own try/catch, so one failing handler does not
/// affect the game or the others.
/// </remarks>
public sealed class Events
{
    private readonly ManagedEvent<Action> enemyKilled = new(nameof(EnemyKilled));
    private readonly ManagedEvent<Action<Weapon>> weaponAcquired = new(nameof(WeaponAcquired));
    private readonly ManagedEvent<Action<PassiveItem, int>> passiveAcquired = new(nameof(PassiveAcquired));
    private readonly ManagedEvent<Action> leveledUp = new(nameof(LeveledUp));
    private readonly ManagedEvent<Action> waveChanged = new(nameof(WaveChanged));
    private readonly ManagedEvent<Action> healthChanged = new(nameof(HealthChanged));
    private readonly ManagedEvent<Action> frameUpdate = new(nameof(FrameUpdate));
    private readonly ManagedEvent<Action> gameReady = new(nameof(GameReady));

    private bool hooked;

    private int lastKillCount;

    /// <summary>Set once the null payload raised by <c>GameManager.Reset</c> has been reported for that event.</summary>
    private bool reportedNullWeapon;
    private bool reportedNullPassive;

    /// <summary>True after the first frame raised <see cref="GameReady"/>; late subscribers can check it.</summary>
    public bool IsGameReady { get; private set; }

    /// <summary>Raised when an enemy dies.</summary>
    public event Action? EnemyKilled
    {
        add { if (value is not null) enemyKilled.Add(value); }
        remove { if (value is not null) enemyKilled.Remove(value); }
    }

    /// <summary>Raised when the player picks up a weapon.</summary>
    public event Action<Weapon>? WeaponAcquired
    {
        add { if (value is not null) weaponAcquired.Add(value); }
        remove { if (value is not null) weaponAcquired.Remove(value); }
    }

    /// <summary>Raised when the player picks up a passive item; the int is its index in the passive list.</summary>
    public event Action<PassiveItem, int>? PassiveAcquired
    {
        add { if (value is not null) passiveAcquired.Add(value); }
        remove { if (value is not null) passiveAcquired.Remove(value); }
    }

    /// <summary>Raised when the player levels up.</summary>
    public event Action? LeveledUp
    {
        add { if (value is not null) leveledUp.Add(value); }
        remove { if (value is not null) leveledUp.Remove(value); }
    }

    /// <summary>Raised when the wave changes.</summary>
    public event Action? WaveChanged
    {
        add { if (value is not null) waveChanged.Add(value); }
        remove { if (value is not null) waveChanged.Remove(value); }
    }

    /// <summary>Raised when the player's health changes.</summary>
    public event Action? HealthChanged
    {
        add { if (value is not null) healthChanged.Add(value); }
        remove { if (value is not null) healthChanged.Remove(value); }
    }

    /// <summary>Raised every frame, before <see cref="GameReady"/> on the first one.</summary>
    public event Action? FrameUpdate
    {
        add { if (value is not null) frameUpdate.Add(value); }
        remove { if (value is not null) frameUpdate.Remove(value); }
    }

    /// <summary>Raised once, on the first frame after the game starts updating.</summary>
    public event Action? GameReady
    {
        add { if (value is not null) gameReady.Add(value); }
        remove { if (value is not null) gameReady.Remove(value); }
    }

    /// <summary>
    /// The game raises <c>EventManager.OnEnemyKilled</c> both when a kill increments the counter and when
    /// <c>GameManager.ResetKills</c> clears it, so the kill count tells a real death from a reset.
    /// </summary>
    internal void OnGameEnemyKilled()
    {
        int count;

        try
        {
            count = GameManager.GetKillCount();
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"event {nameof(EnemyKilled)}: cannot read the kill count: {e.Message}");
            enemyKilled.Raise(static handler => handler());
            return;
        }

        if (count <= lastKillCount)
        {
            lastKillCount = count; // a reset, or a duplicate raise
            return;
        }

        lastKillCount = count;
        enemyKilled.Raise(static handler => handler());
    }

    /// <summary>GameManager.Reset raises the game event with a null weapon; that is not an acquisition.</summary>
    internal void OnGameWeaponAcquired(Weapon weapon)
    {
        if (weapon is null)
        {
            ReportNullPayload(ref reportedNullWeapon, nameof(WeaponAcquired));
            return;
        }

        weaponAcquired.Raise(weapon, static (handler, acquired) => handler(acquired));
    }

    /// <summary>GameManager.Reset raises the game event with a null passive; that is not an acquisition.</summary>
    internal void OnGamePassiveAcquired(PassiveItem passive, int passiveIndex)
    {
        if (passive is null)
        {
            ReportNullPayload(ref reportedNullPassive, nameof(PassiveAcquired));
            return;
        }

        passiveAcquired.Raise((passive, passiveIndex), static (handler, args) => handler(args.passive, args.passiveIndex));
    }

    /// <summary>Logs the first null payload only: Reset runs on every new game, so per-call logging would spam.</summary>
    private static void ReportNullPayload(ref bool reported, string eventName)
    {
        if (reported)
            return;

        reported = true;
        Mod98Plugin.LogInfo($"event {eventName}: ignored the null payload raised by GameManager.Reset (logged once)");
    }

    internal void OnGameLeveledUp() => leveledUp.Raise(static handler => handler());

    internal void OnGameWaveChanged() => waveChanged.Raise(static handler => handler());

    internal void OnGameHealthChanged() => healthChanged.Raise(static handler => handler());

    internal void RaiseFrameUpdate() => frameUpdate.Raise(static handler => handler());

    internal void RaiseGameReady()
    {
        IsGameReady = true;
        gameReady.Raise(static handler => handler());
    }

    /// <summary>Subscribes this facade to <see cref="EventManager"/> once per process.</summary>
    internal void HookGame()
    {
        if (hooked)
            return;

        hooked = true;

        Subscribe(() => EventManager.OnEnemyKilled += OnGameEnemyKilled);
        Subscribe(() => EventManager.OnLeveledUp += OnGameLeveledUp);
        Subscribe(() => EventManager.OnWaveChanged += OnGameWaveChanged);
        Subscribe(() => EventManager.OnHealthChanged += OnGameHealthChanged);
        Subscribe(() => EventManager.OnWeaponAcquired += OnGameWeaponAcquired);
        Subscribe(() => EventManager.OnPassiveAcquired += OnGamePassiveAcquired);
    }

    private static void Subscribe(Action subscription)
    {
        try
        {
            subscription();
        }
        catch (Exception e)
        {
            Mod98Plugin.LogError($"events: subscription to the game failed: {e}");
        }
    }
}
