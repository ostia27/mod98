using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Enemy table behind <see cref="Api.RegisterEnemy"/>: ids, stats, behavior factories and sprite slots.</summary>
internal static class EnemyRegistry
{
    /// <summary>First enum value handed out to mods, chosen above every vanilla enemy.</summary>
    internal const int FirstEnemyId = 9001;

    private sealed class RegisteredEnemy
    {
        public EnemyStats Stats = null!;

        public Func<IReadOnlyList<EnemyBehavior>> Behaviors = null!;

        public int SpriteIndex = -1;
    }

    private static readonly Dictionary<EnemyTypes, RegisteredEnemy> enemies = new();

    private static readonly Dictionary<string, EnemyTypes> ids = new(StringComparer.OrdinalIgnoreCase);

    private static int nextEnemyId = FirstEnemyId;

    /// <summary>Validates the definition, queues its sprite and adds it under a fresh enum value.</summary>
    internal static bool TryRegister(EnemyDefinition? enemy, out string error)
    {
        error = "";

        if (enemy is null)
        {
            error = "enemy is null";
            return false;
        }

        if (string.IsNullOrWhiteSpace(enemy.Id))
        {
            error = "Id is empty";
            return false;
        }

        if (ids.ContainsKey(enemy.Id))
        {
            error = $"enemy '{enemy.Id}' is already registered";
            return false;
        }

        if (enemy.Stats is null)
        {
            error = $"enemy '{enemy.Id}': Stats is null";
            return false;
        }

        if (enemy.Behaviors is null)
        {
            error = $"enemy '{enemy.Id}': Behaviors is null";
            return false;
        }

        int spriteIndex = -1;

        if (enemy.Pixels is null)
        {
            if (enemy.Width != 0 || enemy.Height != 0)
            {
                error = $"enemy '{enemy.Id}': Pixels is null but Width/Height are set";
                return false;
            }
        }
        else
        {
            if (!TryCreateSpriteStrip(enemy, out Color[] strip, out error))
                return false;

            spriteIndex = IconAtlas.RegisterEnemy(strip, IconAtlas.MonsterCell, IconAtlas.MonsterCell);
            if (spriteIndex < 0)
            {
                error = $"enemy '{enemy.Id}': the monster atlas was already built, register enemies during Load()";
                return false;
            }
        }

        var type = (EnemyTypes)nextEnemyId;

        enemies[type] = new RegisteredEnemy
        {
            Stats = enemy.Stats,
            Behaviors = enemy.Behaviors,
            SpriteIndex = spriteIndex,
        };

        ids[enemy.Id] = type;
        nextEnemyId++;

        enemy.EnemyType = type;
        return true;
    }

    /// <summary>Stats a mod registered for this id.</summary>
    internal static bool TryGetStats(EnemyTypes enemyType, [NotNullWhen(true)] out EnemyStats? stats)
    {
        if (enemies.TryGetValue(enemyType, out RegisteredEnemy? enemy))
        {
            stats = enemy.Stats;
            return true;
        }

        stats = null;
        return false;
    }

    /// <summary>Behavior factory a mod registered for this id.</summary>
    internal static bool TryGetBehaviors(
        EnemyTypes enemyType,
        [NotNullWhen(true)] out Func<IReadOnlyList<EnemyBehavior>>? behaviors)
    {
        if (enemies.TryGetValue(enemyType, out RegisteredEnemy? enemy))
        {
            behaviors = enemy.Behaviors;
            return true;
        }

        behaviors = null;
        return false;
    }

    /// <summary>Sprite slot a mod registered for this id, -1 when it supplied no pixels.</summary>
    internal static bool TryGetSpriteIndex(EnemyTypes enemyType, out int spriteIndex)
    {
        if (enemies.TryGetValue(enemyType, out RegisteredEnemy? enemy))
        {
            spriteIndex = enemy.SpriteIndex;
            return true;
        }

        spriteIndex = -1;
        return false;
    }

    /// <summary>True if a mod owns this id.</summary>
    internal static bool IsRegistered(EnemyTypes enemyType) => enemies.ContainsKey(enemyType);

    /// <summary>Normalizes mod pixels to a four-frame strip, repeating a single frame.</summary>
    private static bool TryCreateSpriteStrip(EnemyDefinition enemy, out Color[] strip, out string error)
    {
        strip = Array.Empty<Color>();
        error = "";

        int cell = IconAtlas.MonsterCell;
        int frames = IconAtlas.MonsterFrames;
        int width = enemy.Width;
        int height = enemy.Height;

        bool singleFrame = width == cell && height == cell;
        bool fullStrip = width == cell * frames && height == cell;

        if (!singleFrame && !fullStrip)
        {
            error = $"enemy '{enemy.Id}': sprite is {width}x{height}, expected {cell}x{cell} or {cell * frames}x{cell}";
            return false;
        }

        Color[] pixels = enemy.Pixels!;
        if (pixels.LongLength < (long)width * height)
        {
            error = $"enemy '{enemy.Id}': {pixels.LongLength} pixels given, {width}x{height} expected";
            return false;
        }

        if (fullStrip)
        {
            strip = pixels;
            return true;
        }

        int framePixels = cell * cell;
        strip = new Color[framePixels * frames];

        for (int frame = 0; frame < frames; frame++)
            Array.Copy(pixels, 0, strip, frame * framePixels, framePixels);

        return true;
    }
}
