using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using DesktopSurvivors.Behaviors.Enemies;
using DesktopSurvivors.GameObjects.Factories;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Enemy table behind <see cref="Api.RegisterEnemy(EnemyDefinition)"/>: ids, stats, behavior factories and sprite slots.</summary>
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

    /// <summary>
    /// Validates the definition, loads <see cref="EnemyDefinition.Texture"/> when that is set,
    /// queues its sprite and adds it under a fresh enum value.
    /// </summary>
    /// <param name="enemy">Definition to register.</param>
    /// <param name="owner">Assembly whose directory holds the texture; only needed when the texture is set.</param>
    /// <param name="error">Reason of the rejection, empty on success.</param>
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

        enemies[type] = new RegisteredEnemy
        {
            Stats = enemy.Stats,
            Behaviors = enemy.Behaviors,
            SpriteIndex = spriteIndex,
        };

        ids[enemy.Id] = type;
        nextEnemyId++;

        enemy.EnemyType = type;

        // Pixels loaded from Texture are committed only now, so a rejected definition can be fixed and retried.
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

    /// <summary>
    /// Loads <see cref="EnemyDefinition.Texture"/> relative to <paramref name="owner"/> and reports the pixels,
    /// their size and their frame count, so the registration path below is the same for both sources.
    /// The definition is not modified here: a rejected registration leaves it untouched.
    /// </summary>
    /// <param name="enemy">Definition whose <see cref="EnemyDefinition.Texture"/> is read.</param>
    /// <param name="owner">Assembly whose directory holds the texture.</param>
    /// <param name="pixels">Decoded pixels, 48x48 or 4*48x48.</param>
    /// <param name="width">Width of the decoded image.</param>
    /// <param name="height">Height of the decoded image.</param>
    /// <param name="frames">Frames the image holds: 1 for 48x48, 4 for 192x48.</param>
    /// <param name="error">Reason of the failure, empty on success.</param>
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

        string texture = enemy.Texture!;
        string path = Path.HasExtension(texture) ? texture : texture + ".png";

        // LoadPixels resolves the path next to the owner DLL and logs a missing or undecodable file itself.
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

    /// <summary>Normalizes mod pixels to a four-frame strip, repeating a single frame.</summary>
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
