using System;
using System.Collections.Generic;
using DesktopSurvivors.GameObjects.Factories;

namespace Mod98;

public sealed class WaveDefinition
{
    public string Id { get; set; } = "";

    public IReadOnlyList<EnemyTypes> EnemyPool { get; set; } = Array.Empty<EnemyTypes>();

    public float SpawnRate { get; set; }

    public int MinAmount { get; set; }

    public string ZoneId { get; set; } = "";
}
