using System;
using System.Collections.Generic;
using System.Diagnostics;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

/// <summary>
/// Runtime extension of the game's atlases.
/// The game has no shared "give me the icon rectangle" function: 12+ places compute <c>36 * SpriteIndex</c>
/// themselves, but all of them take the texture from <see cref="ResourceManager.GetSprite"/>, so returning an
/// atlas with the mod cells appended is enough — those places pick it up without patches.
/// </summary>
internal static class IconAtlas
{
    /// <summary>Edge of one monster cell; an enemy sprite is four cells in a row.</summary>
    internal const int MonsterCell = 48;

    /// <summary>Frames one mod enemy occupies in the monster atlas.</summary>
    internal const int MonsterFrames = 4;

    // Vanilla monster atlas layout: 40 cells per row, so ten enemies fit in one row.
    private const int MonsterColumns = 40;
    private const int EnemiesPerRow = MonsterColumns / MonsterFrames;

    private static readonly SpriteID[] MonsterAtlases =
    {
        SpriteID.Spr_Monsters_Normal,
        SpriteID.Spr_Monsters_Outlined,
    };

    private sealed class Spec
    {
        public int Cell;
        public int Rows;
        public int BaseSlot;
        public List<Art> Icons = new();
        public List<Art> Enemies = new();
        public bool Built;
        public int EnemyRowStart = -1;
    }

    private sealed class Art
    {
        public int Width;
        public int Height;
        public Color[] Pixels = Array.Empty<Color>();
    }

    private static readonly Dictionary<SpriteID, Spec> Atlases = new()
    {
        // 36x36, five rows: row 0 is the plain icon, rows 1..4 animate the evolved weapon.
        [SpriteID.Spr_UI_WeaponIcons] = new Spec { Cell = 36, Rows = 5, BaseSlot = 32 },
        // 32x32, one row.
        [SpriteID.Spr_UI_PassiveIcons] = new Spec { Cell = 32, Rows = 1, BaseSlot = 32 },
        // Monster atlases only grow by whole rows, so mod art never overwrites vanilla cells.
        [SpriteID.Spr_Monsters_Normal] = new Spec { Cell = MonsterCell },
        [SpriteID.Spr_Monsters_Outlined] = new Spec { Cell = MonsterCell },
    };

    /// <summary>Reserves a cell and returns the index to use for <c>SpriteIndex</c>, or -1 when the atlas is already built.</summary>
    public static int Register(SpriteID atlasId, Color[] pixels, int width, int height)
    {
        Spec spec = Atlases[atlasId];

        if (spec.Built)
        {
            Mod98Plugin.LogError($"icon for {atlasId} rejected: the atlas was already built, register icons during Load()");
            return -1;
        }

        int slot = spec.BaseSlot + spec.Icons.Count;

        spec.Icons.Add(new Art
        {
            Width = width,
            Height = height,
            Pixels = pixels ?? throw new ArgumentNullException(nameof(pixels)),
        });

        return slot;
    }

    /// <summary>Appends one enemy sprite strip to both monster atlases and returns its index, or -1 when they are already built.</summary>
    public static int RegisterEnemy(Color[] pixels, int width, int height)
    {
        if (Atlases[SpriteID.Spr_Monsters_Normal].Built || Atlases[SpriteID.Spr_Monsters_Outlined].Built)
            return -1;

        foreach (SpriteID id in MonsterAtlases)
            Atlases[id].Enemies.Add(new Art { Width = width, Height = height, Pixels = pixels });

        return Atlases[SpriteID.Spr_Monsters_Normal].Enemies.Count - 1;
    }

    /// <summary>Pixel origin of frame 0 of a mod enemy, or false when that atlas has not been extended yet.</summary>
    public static bool TryGetEnemyFrame(SpriteID atlasId, int enemyIndex, out int x, out int y)
    {
        x = 0;
        y = 0;

        if (!Atlases.TryGetValue(atlasId, out Spec? spec) || spec.EnemyRowStart < 0)
            return false;

        if (enemyIndex < 0 || enemyIndex >= spec.Enemies.Count)
            return false;

        x = enemyIndex % EnemiesPerRow * MonsterFrames * spec.Cell;
        y = (spec.EnemyRowStart + enemyIndex / EnemiesPerRow) * spec.Cell;
        return true;
    }

    /// <summary>First call for an extended atlas returns the extended texture.</summary>
    public static void OnSpriteResolved(SpriteID id, ref Texture2D result)
    {
        if (result is null || !Atlases.TryGetValue(id, out Spec? spec))
            return;
        if (spec.Built || (spec.Icons.Count == 0 && spec.Enemies.Count == 0))
            return;

        var sw = Stopwatch.StartNew();

        GraphicsDevice device = SurvivorGame.GetGraphicsDevice();
        if (device is null)
        {
            Mod98Plugin.LogError($"atlas {id}: no GraphicsDevice, icons stay unregistered");
            return;
        }

        spec.Built = true;

        int vanillaCols = Math.Max(1, result.Width / spec.Cell);
        int vanillaRows = Math.Max(1, result.Height / spec.Cell);
        int enemyRows = (spec.Enemies.Count + EnemiesPerRow - 1) / EnemiesPerRow;

        int cols = spec.Enemies.Count > 0
            ? Math.Max(vanillaCols, MonsterColumns)
            : Math.Max(vanillaCols, spec.BaseSlot + spec.Icons.Count);
        int rows = Math.Max(vanillaRows, spec.Rows) + enemyRows;

        int width = cols * spec.Cell;
        int height = rows * spec.Cell;

        var vanilla = new Color[result.Width * result.Height];
        result.GetData(vanilla);

        var pixels = new Color[width * height];

        for (int y = 0; y < result.Height; y++)
            Array.Copy(vanilla, y * result.Width, pixels, y * width, result.Width);

        // Icons are repeated on every row: the weapon atlas animates the evolved icon down the rows.
        for (int i = 0; i < spec.Icons.Count; i++)
        {
            Art icon = spec.Icons[i];
            int x0 = (spec.BaseSlot + i) * spec.Cell;

            for (int row = 0; row < rows; row++)
                Blit(pixels, width, icon, x0, row * spec.Cell, spec.Cell, spec.Cell);
        }

        spec.EnemyRowStart = vanillaRows;

        for (int i = 0; i < spec.Enemies.Count; i++)
        {
            Art enemy = spec.Enemies[i];
            int x0 = i % EnemiesPerRow * MonsterFrames * spec.Cell;
            int y0 = (vanillaRows + i / EnemiesPerRow) * spec.Cell;

            for (int frame = 0; frame < MonsterFrames; frame++)
            {
                int srcX = enemy.Width >= spec.Cell * MonsterFrames ? frame * spec.Cell : 0;
                Blit(pixels, width, enemy, srcX, 0, x0 + frame * spec.Cell, y0, spec.Cell, spec.Cell);
            }
        }

        var extended = new Texture2D(device, width, height);
        extended.SetData(pixels);

        try
        {
            var cache = AccessTools.FieldRefAccess<ResourceManager, Dictionary<SpriteID, Texture2D>>("_sprites");
            cache(ResourceManager.Instance)[id] = extended;
        }
        catch (Exception)
        {
            // The texture is returned anyway; a stale cache only costs one rebuild.
        }

        Mod98Plugin.LogInfo(
            $"atlas {id} extended: {result.Width}x{result.Height} -> {width}x{height}, " +
            $"mod cells={spec.Icons.Count + spec.Enemies.Count}, {sw.Elapsed.TotalMilliseconds:F1} ms, " +
            $"{width * height * 4 / 1024 / 1024.0:F1} MB");

        result = extended;
    }

    private static void Blit(Color[] target, int targetWidth, Art art, int x0, int y0, int maxWidth, int maxHeight) =>
        Blit(target, targetWidth, art, 0, 0, x0, y0, maxWidth, maxHeight);

    private static void Blit(Color[] target, int targetWidth, Art art,
                             int srcX, int srcY, int x0, int y0, int width, int height)
    {
        int copyW = Math.Min(Math.Min(width, art.Width - srcX), art.Width);
        int copyH = Math.Min(Math.Min(height, art.Height - srcY), art.Height);

        for (int y = 0; y < copyH; y++)
        {
            int srcRow = (srcY + y) * art.Width + srcX;
            int dstRow = (y0 + y) * targetWidth + x0;

            for (int x = 0; x < copyW; x++)
            {
                Color c = art.Pixels[srcRow + x];
                // Game atlases come from the content pipeline with premultiplied alpha, so mod pixels are
                // converted the same way; otherwise every mod sprite gets a dark fringe.
                if (c.A is > 0 and < 255)
                {
                    c.R = (byte)(c.R * c.A / 255);
                    c.G = (byte)(c.G * c.A / 255);
                    c.B = (byte)(c.B * c.A / 255);
                }

                target[dstRow + x] = c;
            }
        }
    }
}
