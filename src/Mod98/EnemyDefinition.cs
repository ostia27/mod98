using System;
using System.Collections.Generic;
using System.Reflection;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

public sealed class EnemyDefinition
{
    public string Id { get; set; } = "";

    public EnemyStats? Stats { get; set; }

    public Func<IReadOnlyList<EnemyBehavior>>? Behaviors { get; set; }

    public Color[]? Pixels { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public string? Texture { get; set; }

    public int FrameWidth { get; set; }

    public int FrameHeight { get; set; }

    public int FrameCount { get; set; }

    public EnemyTypes EnemyType { get; internal set; } = (EnemyTypes)(-1);
}
