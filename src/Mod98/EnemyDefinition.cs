using System;
using System.Collections.Generic;
using System.Reflection;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Describes an enemy that <see cref="Api.RegisterEnemy(EnemyDefinition)"/> adds to the game's enemy tables.</summary>
public sealed class EnemyDefinition
{
    /// <summary>Mod-chosen identifier of the enemy, compared case-insensitively.</summary>
    public string Id { get; set; } = "";

    /// <summary>Health, speed, power and spawn cap of the enemy; required.</summary>
    public EnemyStats? Stats { get; set; }

    /// <summary>Called on every spawn and must return fresh behavior instances; required.</summary>
    public Func<IReadOnlyList<EnemyBehavior>>? Behaviors { get; set; }

    /// <summary>
    /// Sprite pixels, 48x48 for one frame or 192x48 for four; null shows vanilla cell 0.
    /// Set either this or <see cref="Texture"/>, not both.
    /// </summary>
    public Color[]? Pixels { get; set; }

    /// <summary>Width of <see cref="Pixels"/>; when <see cref="Texture"/> is used it is filled from the image.</summary>
    public int Width { get; set; }

    /// <summary>Height of <see cref="Pixels"/>; when <see cref="Texture"/> is used it is filled from the image.</summary>
    public int Height { get; set; }

    /// <summary>
    /// Texture file relative to the mod DLL: 48x48 for one frame or 192x48 for four.
    /// It is read with <see cref="Api.LoadPixels(Assembly, string, out int, out int)"/> during registration;
    /// a path without an extension gets <c>.png</c> appended. Set either this or <see cref="Pixels"/>, not both.
    /// </summary>
    public string? Texture { get; set; }

    /// <summary>Width of one frame in <see cref="Texture"/>; 0 means 48 and the image is checked against it.</summary>
    public int FrameWidth { get; set; }

    /// <summary>Height of one frame in <see cref="Texture"/>; 0 means 48 and the image is checked against it.</summary>
    public int FrameHeight { get; set; }

    /// <summary>Number of frames in <see cref="Texture"/>; 0 derives one frame from 48x48 and four from 192x48.</summary>
    public int FrameCount { get; set; }

    /// <summary>Value the enemy received in <c>EnemyTypes</c>, or -1 before registration.</summary>
    public EnemyTypes EnemyType { get; internal set; } = (EnemyTypes)(-1);
}
