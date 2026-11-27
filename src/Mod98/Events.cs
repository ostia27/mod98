using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.Behaviors.Projectile;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.DesktopSurvivors.Managers;
using DesktopSurvivors.Items.Passives;
using DesktopSurvivors.Managers;

namespace Mod98;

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

    internal void Raise(Action<T> invoke) =>
        Raise(invoke, static (handler, call) => call(handler));

    internal void Raise<TArg>(TArg arg, Action<T, TArg> invoke)
    {
        if (!HasHandlers)
            return;

        T[] cached = snapshot ??= handlers.ToArray();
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
        Remove(handler);
        Mod98Plugin.LogError(
            $"event {name}: {Describe(handler)} disabled after {FailuresBeforeDisable} consecutive failures");
    }

    private static string Describe(T handler) =>
        handler.Method.DeclaringType is null
            ? handler.Method.Name
            : $"{handler.Method.DeclaringType.FullName}.{handler.Method.Name}";
}

public sealed class Events
{
    private readonly ManagedEvent<Action> enemyKilled = new(nameof(EnemyKilled));
    private readonly ManagedEvent<Action<Enemy, Weapon?, Projectile?>> enemyDied = new(nameof(EnemyDied));
    private readonly ManagedEvent<Action<EnemyDamageContext>> beforeEnemyDamaged = new(nameof(BeforeEnemyDamaged));
    private readonly ManagedEvent<Action<PlayerDamageContext>> beforePlayerDamaged = new(nameof(BeforePlayerDamaged));
    private readonly ManagedEvent<Action<Weapon>> weaponAcquired = new(nameof(WeaponAcquired));
    private readonly ManagedEvent<Action<PassiveItem, int>> passiveAcquired = new(nameof(PassiveAcquired));
    private readonly ManagedEvent<Action> leveledUp = new(nameof(LeveledUp));
    private readonly ManagedEvent<Action> waveChanged = new(nameof(WaveChanged));
    private readonly ManagedEvent<Action> healthChanged = new(nameof(HealthChanged));
    private readonly ManagedEvent<Action<ZoneManager.ZoneIDs, ZoneManager.GameMode>> runStarted = new(nameof(RunStarted));
    private readonly ManagedEvent<Action> runEnded = new(nameof(RunEnded));
    private readonly ManagedEvent<Action<int>> floorChanged = new(nameof(FloorChanged));
    private readonly ManagedEvent<Action<RoomData>> roomEntered = new(nameof(RoomEntered));
    private readonly ManagedEvent<Action<RoomData>> roomCleared = new(nameof(RoomCleared));
    private readonly ManagedEvent<Action> frameUpdate = new(nameof(FrameUpdate));
    private readonly ManagedEvent<Action> gameReady = new(nameof(GameReady));

    private bool hooked;
    private int lastKillCount;
    private bool reportedNullWeapon;
    private bool reportedNullPassive;

    public bool IsGameReady { get; private set; }

    public event Action? EnemyKilled
    {
        add { if (value is not null) enemyKilled.Add(value); }
        remove { if (value is not null) enemyKilled.Remove(value); }
    }

    public event Action<Enemy, Weapon?, Projectile?>? EnemyDied
    {
        add { if (value is not null) enemyDied.Add(value); }
        remove { if (value is not null) enemyDied.Remove(value); }
    }

    public event Action<EnemyDamageContext>? BeforeEnemyDamaged
    {
        add { if (value is not null) beforeEnemyDamaged.Add(value); }
        remove { if (value is not null) beforeEnemyDamaged.Remove(value); }
    }

    public event Action<PlayerDamageContext>? BeforePlayerDamaged
    {
        add { if (value is not null) beforePlayerDamaged.Add(value); }
        remove { if (value is not null) beforePlayerDamaged.Remove(value); }
    }

    public event Action<Weapon>? WeaponAcquired
    {
        add { if (value is not null) weaponAcquired.Add(value); }
        remove { if (value is not null) weaponAcquired.Remove(value); }
    }

    public event Action<PassiveItem, int>? PassiveAcquired
    {
        add { if (value is not null) passiveAcquired.Add(value); }
        remove { if (value is not null) passiveAcquired.Remove(value); }
    }

    public event Action? LeveledUp
    {
        add { if (value is not null) leveledUp.Add(value); }
        remove { if (value is not null) leveledUp.Remove(value); }
    }

    public event Action? WaveChanged
    {
        add { if (value is not null) waveChanged.Add(value); }
        remove { if (value is not null) waveChanged.Remove(value); }
    }

    public event Action? HealthChanged
    {
        add { if (value is not null) healthChanged.Add(value); }
        remove { if (value is not null) healthChanged.Remove(value); }
    }

    public event Action<ZoneManager.ZoneIDs, ZoneManager.GameMode>? RunStarted
    {
        add { if (value is not null) runStarted.Add(value); }
        remove { if (value is not null) runStarted.Remove(value); }
    }

    public event Action? RunEnded
    {
        add { if (value is not null) runEnded.Add(value); }
        remove { if (value is not null) runEnded.Remove(value); }
    }

    public event Action<int>? FloorChanged
    {
        add { if (value is not null) floorChanged.Add(value); }
        remove { if (value is not null) floorChanged.Remove(value); }
    }

    public event Action<RoomData>? RoomEntered
    {
        add { if (value is not null) roomEntered.Add(value); }
        remove { if (value is not null) roomEntered.Remove(value); }
    }

    public event Action<RoomData>? RoomCleared
    {
        add { if (value is not null) roomCleared.Add(value); }
        remove { if (value is not null) roomCleared.Remove(value); }
    }

    public event Action? FrameUpdate
    {
        add { if (value is not null) frameUpdate.Add(value); }
        remove { if (value is not null) frameUpdate.Remove(value); }
    }

    public event Action? GameReady
    {
        add { if (value is not null) gameReady.Add(value); }
        remove { if (value is not null) gameReady.Remove(value); }
    }

    internal bool HasBeforeEnemyDamagedHandlers => beforeEnemyDamaged.HasHandlers;

    internal bool HasBeforePlayerDamagedHandlers => beforePlayerDamaged.HasHandlers;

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
            lastKillCount = count;
            return;
        }

        lastKillCount = count;
        enemyKilled.Raise(static handler => handler());
    }

    internal void OnGameWeaponAcquired(Weapon weapon)
    {
        if (weapon is null)
        {
            ReportNullPayload(ref reportedNullWeapon, nameof(WeaponAcquired));
            return;
        }

        weaponAcquired.Raise(weapon, static (handler, acquired) => handler(acquired));
    }

    internal void OnGamePassiveAcquired(PassiveItem passive, int passiveIndex)
    {
        if (passive is null)
        {
            ReportNullPayload(ref reportedNullPassive, nameof(PassiveAcquired));
            return;
        }

        passiveAcquired.Raise((passive, passiveIndex), static (handler, args) => handler(args.passive, args.passiveIndex));
    }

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

    internal void RaiseEnemyDied(Enemy enemy, Weapon? weapon, Projectile? projectile) =>
        enemyDied.Raise((enemy, weapon, projectile), static (handler, args) => handler(args.enemy, args.weapon, args.projectile));

    internal void RaiseBeforeEnemyDamaged(EnemyDamageContext context) =>
        beforeEnemyDamaged.Raise(context, static (handler, ctx) => handler(ctx));

    internal void RaiseBeforePlayerDamaged(PlayerDamageContext context) =>
        beforePlayerDamaged.Raise(context, static (handler, ctx) => handler(ctx));

    internal void RaiseRunStarted(ZoneManager.ZoneIDs zone, ZoneManager.GameMode mode) =>
        runStarted.Raise((zone, mode), static (handler, args) => handler(args.zone, args.mode));

    internal void RaiseRunEnded() => runEnded.Raise(static handler => handler());

    internal void RaiseFloorChanged(int floor) =>
        floorChanged.Raise(floor, static (handler, f) => handler(f));

    internal void RaiseRoomEntered(RoomData room) =>
        roomEntered.Raise(room, static (handler, r) => handler(r));

    internal void RaiseRoomCleared(RoomData room) =>
        roomCleared.Raise(room, static (handler, r) => handler(r));

    internal void RaiseFrameUpdate() => frameUpdate.Raise(static handler => handler());

    internal void RaiseGameReady()
    {
        IsGameReady = true;
        gameReady.Raise(static handler => handler());
    }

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
