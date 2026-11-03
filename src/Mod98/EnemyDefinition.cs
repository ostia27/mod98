using System;
using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Describes an enemy that <see cref="Api.RegisterEnemy"/> adds to the game's enemy tables.</summary>
public sealed class EnemyDefinition
{
    /// <summary>Mod-chosen identifier of the enemy, compared case-insensitively.</summary>
    public string Id { get; set; } = "";

    /// <summary>Health, speed, power and spawn cap of the enemy; required.</summary>
    public EnemyStats? Stats { get; set; }

    /// <summary>Called on every spawn and must return fresh behavior instances; required.</summary>
    public Func<IReadOnlyList<EnemyBehavior>>? Behaviors { get; set; }

    /// <summary>Sprite pixels, 48x48 for one frame or 192x48 for four; null shows vanilla cell 0.</summary>
    public Color[]? Pixels { get; set; }

    /// <summary>Width of <see cref="Pixels"/>.</summary>
    public int Width { get; set; }

    /// <summary>Height of <see cref="Pixels"/>.</summary>
    public int Height { get; set; }

    /// <summary>Value the enemy received in <c>EnemyTypes</c>, or -1 before registration.</summary>
    public EnemyTypes EnemyType { get; internal set; } = (EnemyTypes)(-1);
}
