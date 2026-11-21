using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

internal static class EnemyRegistry
{
    internal const int FirstEnemyId = 9001;

    private readonly record struct RegisteredEnemy(
        EnemyStats Stats,
        Func<IReadOnlyList<EnemyBehavior>> Behaviors,
        int SpriteIndex);

    private static readonly Dictionary<EnemyTypes, RegisteredEnemy> enemies = new();

    private static readonly Dictionary<string, EnemyTypes> ids = new(StringComparer.OrdinalIgnoreCase);

    private static int nextEnemyId = FirstEnemyId;

    internal static bool TryRegister(EnemyDefinition? enemy, Assembly? owner, out string error)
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

        Color[]? pixels = enemy.Pixels;
        int width = enemy.Width;
        int height = enemy.Height;
        int frames = 0;

        if (!string.IsNullOrWhiteSpace(enemy.Texture))
        {
            if (!TryLoadTexture(enemy, owner, out pixels, out width, out height, out frames, out error))
                return false;
        }

        int spriteIndex = -1;

        if (pixels is null)
        {
            if (width != 0 || height != 0)
            {
                error = $"enemy '{enemy.Id}': Pixels is null but Width/Height are set";
                return false;
            }
        }
        else
        {
            if (!TryCreateSpriteStrip(enemy, pixels, width, height, out Color[] strip, out error))
                return false;

            spriteIndex = IconAtlas.RegisterEnemy(
                strip, IconAtlas.MonsterCell * IconAtlas.MonsterFrames, IconAtlas.MonsterCell);
            if (spriteIndex < 0)
            {
                error = $"enemy '{enemy.Id}': the monster atlas was already built, register enemies during Load()";
                return false;
            }
        }

        var type = (EnemyTypes)nextEnemyId;

        enemies[type] = new RegisteredEnemy(enemy.Stats, enemy.Behaviors, spriteIndex);

        ids[enemy.Id] = type;
        nextEnemyId++;

        enemy.EnemyType = type;

        if (!string.IsNullOrWhiteSpace(enemy.Texture))
        {
            enemy.Pixels = pixels;
            enemy.Width = width;
            enemy.Height = height;
            enemy.FrameWidth = IconAtlas.MonsterCell;
            enemy.FrameHeight = IconAtlas.MonsterCell;
            enemy.FrameCount = frames;
        }

        return true;
    }

    internal static bool TryGetStats(EnemyTypes enemyType, [NotNullWhen(true)] out EnemyStats? stats)
    {
        if (enemies.TryGetValue(enemyType, out RegisteredEnemy enemy))
        {
            stats = enemy.Stats;
            return true;
        }

        stats = null;
        return false;
    }

    internal static bool TryGetBehaviors(
        EnemyTypes enemyType,
        [NotNullWhen(true)] out Func<IReadOnlyList<EnemyBehavior>>? behaviors)
    {
        if (enemies.TryGetValue(enemyType, out RegisteredEnemy enemy))
        {
            behaviors = enemy.Behaviors;
            return true;
        }

        behaviors = null;
        return false;
    }

    internal static bool TryGetSpriteIndex(EnemyTypes enemyType, out int spriteIndex)
    {
        if (enemies.TryGetValue(enemyType, out RegisteredEnemy enemy))
        {
            spriteIndex = enemy.SpriteIndex;
            return true;
        }

        spriteIndex = -1;
        return false;
    }

    internal static bool IsRegistered(EnemyTypes enemyType) => enemies.ContainsKey(enemyType);

    internal static List<EnemyTypes> FilterValid(IReadOnlyList<EnemyTypes>? source)
    {
        if (source is null || source.Count == 0)
            return new List<EnemyTypes>();

        var result = new List<EnemyTypes>(source.Count);
        foreach (EnemyTypes type in source)
        {
            if (!Enum.IsDefined(typeof(EnemyTypes), type) && !IsRegistered(type))
                continue;

            if (!result.Contains(type))
                result.Add(type);
        }

        return result;
    }

    private static bool TryLoadTexture(
        EnemyDefinition enemy,
        Assembly? owner,
        out Color[]? pixels,
        out int width,
        out int height,
        out int frames,
        out string error)
    {
        pixels = null;
        width = 0;
        height = 0;
        frames = 0;
        error = "";

        if (enemy.Pixels is not null)
        {
            error = $"enemy '{enemy.Id}': Pixels and Texture are both set, use one";
            return false;
        }

        if (owner is null)
        {
            error = $"enemy '{enemy.Id}': Texture needs the owning mod assembly, " +
                    $"use {nameof(Api.RegisterEnemy)}(owner, enemy)";
            return false;
        }

        string path = Api.EnsureExtension(enemy.Texture!, ".png");

        Color[]? loaded = Api.LoadPixels(owner, path, out int imageWidth, out int imageHeight);
        if (loaded is null)
        {
            error = $"enemy '{enemy.Id}': texture '{path}' could not be loaded";
            return false;
        }

        int cell = IconAtlas.MonsterCell;
        int stripFrames = IconAtlas.MonsterFrames;

        bool singleFrame = imageWidth == cell && imageHeight == cell;
        bool fullStrip = imageWidth == cell * stripFrames && imageHeight == cell;

        if (!singleFrame && !fullStrip)
        {
            error = $"enemy '{enemy.Id}': texture '{path}' is {imageWidth}x{imageHeight}, " +
                    $"expected {cell}x{cell} or {cell * stripFrames}x{cell}";
            return false;
        }

        int imageFrames = fullStrip ? stripFrames : 1;

        if (enemy.FrameWidth != 0 && enemy.FrameWidth != cell)
        {
            error = $"enemy '{enemy.Id}': FrameWidth is {enemy.FrameWidth}, but a frame is {cell} pixels wide";
            return false;
        }

        if (enemy.FrameHeight != 0 && enemy.FrameHeight != cell)
        {
            error = $"enemy '{enemy.Id}': FrameHeight is {enemy.FrameHeight}, but a frame is {cell} pixels high";
            return false;
        }

        if (enemy.FrameCount != 0 && enemy.FrameCount != imageFrames)
        {
            error = $"enemy '{enemy.Id}': FrameCount is {enemy.FrameCount}, " +
                    $"but texture '{path}' holds {imageFrames} frame(s)";
            return false;
        }

        pixels = loaded;
        width = imageWidth;
        height = imageHeight;
        frames = imageFrames;
        return true;
    }

    private static bool TryCreateSpriteStrip(
        EnemyDefinition enemy,
        Color[] pixels,
        int width,
        int height,
        out Color[] strip,
        out string error)
    {
        strip = Array.Empty<Color>();
        error = "";

        int cell = IconAtlas.MonsterCell;
        int frames = IconAtlas.MonsterFrames;

        bool singleFrame = width == cell && height == cell;
        bool fullStrip = width == cell * frames && height == cell;

        if (!singleFrame && !fullStrip)
        {
            error = $"enemy '{enemy.Id}': sprite is {width}x{height}, expected {cell}x{cell} or {cell * frames}x{cell}";
            return false;
        }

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
