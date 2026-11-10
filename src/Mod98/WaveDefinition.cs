using System;
using System.Collections.Generic;
using DesktopSurvivors.GameObjects.Factories;

namespace Mod98;

/// <summary>Describes a wave that <see cref="Api.RegisterWave"/> puts in place of the wave the game generates.</summary>
public sealed class WaveDefinition
{
    /// <summary>Mod-chosen identifier of the wave, compared case-insensitively.</summary>
    public string Id { get; set; } = "";

    /// <summary>Enemies the wave spawns: vanilla values or ids registered with <see cref="Api.RegisterEnemy(EnemyDefinition)"/>; at least one valid value is required.</summary>
    public IReadOnlyList<EnemyTypes> EnemyPool { get; set; } = Array.Empty<EnemyTypes>();

    /// <summary>Seconds between spawn ticks, which the game treats as an interval, so smaller values spawn faster.</summary>
    public float SpawnRate { get; set; }

    /// <summary>Enemy count the wave keeps on the field before player danger raises it, capped at 300 by the game.</summary>
    public int MinAmount { get; set; }

    /// <summary>Zone the wave replaces waves in: an id registered with <see cref="Api.RegisterZone"/> or a vanilla <c>ZoneManager.ZoneIDs</c> name; empty means every zone.</summary>
    public string ZoneId { get; set; } = "";
}
