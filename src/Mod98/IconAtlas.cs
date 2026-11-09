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
/// A dozen call sites compute the icon rectangle from <c>SpriteIndex</c>, but they all read the texture from
/// <see cref="ResourceManager.GetSprite"/>. Returning the atlas with mod cells appended therefore reaches
/// every caller without patching them.
/// </summary>
internal static class IconAtlas
{
    /// <summary>Edge of one monster cell; an enemy sprite is four cells in a row.</summary>
    internal const int MonsterCell = 48;

    /// <summary>Edge of one weapon icon cell, as the game draws it.</summary>
    internal const int WeaponCell = 36;

    /// <summary>Edge of one passive icon cell, as the game draws it.</summary>
    internal const int PassiveCell = 32;

    /// <summary>Edge of one cursor cell, as the game draws it.</summary>
    internal const int CursorCell = 32;

    /// <summary>First free column in the vanilla cursor atlas (896 / 32).</summary>
    private const int CursorBaseSlot = 28;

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

    private sealed class AtlasState
    {
        public int Cell;
        public int Rows;
        public int BaseSlot;
        public List<SpriteImage> Icons = new();
        public List<SpriteImage> Enemies = new();
        public bool Built;

        /// <summary>Set after a failed or impossible build so a per-frame sprite lookup cannot retry it forever.</summary>
        public bool Failed;

        public int EnemyRowStart = -1;
    }

    private sealed class SpriteImage
    {
        public int Width;
        public int Height;
        public Color[] Pixels = Array.Empty<Color>();
    }

    private static readonly Dictionary<SpriteID, AtlasState> Atlases = new()
    {
        // 36x36, five rows: row 0 is the plain icon, rows 1..4 animate the evolved weapon.
        [SpriteID.Spr_UI_WeaponIcons] = new AtlasState { Cell = WeaponCell, Rows = 5, BaseSlot = 32 },
        // 32x32, one row.
        [SpriteID.Spr_UI_PassiveIcons] = new AtlasState { Cell = PassiveCell, Rows = 1, BaseSlot = 32 },
        // 32x32 cursor cells; one column per cursor.
        [SpriteID.Spr_UI_CursorIcons] = new AtlasState { Cell = CursorCell, BaseSlot = CursorBaseSlot },
        // Monster atlases only grow by whole rows, so mod images never overwrite vanilla cells.
        [SpriteID.Spr_Monsters_Normal] = new AtlasState { Cell = MonsterCell },
        [SpriteID.Spr_Monsters_Outlined] = new AtlasState { Cell = MonsterCell },
    };

    /// <summary>Reserves a cell and returns the index to use for <c>SpriteIndex</c>, or -1 when the atlas is already built.</summary>
    public static int Register(SpriteID atlasId, Color[] pixels, int width, int height)
    {
        AtlasState layout = Atlases[atlasId];

        if (layout.Built)
        {
            Mod98Plugin.LogError($"icon for {atlasId} rejected: the atlas was already built, register icons during Load()");
            return -1;
        }

        int slot = layout.BaseSlot + layout.Icons.Count;

        layout.Icons.Add(new SpriteImage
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
            Atlases[id].Enemies.Add(new SpriteImage { Width = width, Height = height, Pixels = pixels });

        return Atlases[SpriteID.Spr_Monsters_Normal].Enemies.Count - 1;
    }

    /// <summary>Pixel origin of frame 0 of a mod enemy, or false when that atlas has not been extended yet.</summary>
    public static bool TryGetEnemyFrame(SpriteID atlasId, int enemyIndex, out int x, out int y)
    {
        x = 0;
        y = 0;

        if (!Atlases.TryGetValue(atlasId, out AtlasState? layout) || layout.EnemyRowStart < 0)
            return false;

        if (enemyIndex < 0 || enemyIndex >= layout.Enemies.Count)
            return false;

        x = enemyIndex % EnemiesPerRow * MonsterFrames * layout.Cell;
        y = (layout.EnemyRowStart + enemyIndex / EnemiesPerRow) * layout.Cell;
        return true;
    }

    /// <summary>First call for an extended atlas returns the extended texture.</summary>
    public static void OnSpriteResolved(SpriteID id, ref Texture2D result)
    {
        if (result is null || !Atlases.TryGetValue(id, out AtlasState? layout))
            return;
        if (layout.Built || layout.Failed || (layout.Icons.Count == 0 && layout.Enemies.Count == 0))
            return;

        var sw = Stopwatch.StartNew();

        GraphicsDevice device = SurvivorGame.GetGraphicsDevice();
        if (device is null)
        {
            Mod98Plugin.LogError($"atlas {id}: no GraphicsDevice, icons stay unregistered");
            return;
        }

        int vanillaCols = Math.Max(1, result.Width / layout.Cell);
        int vanillaRows = Math.Max(1, result.Height / layout.Cell);
        int enemyRows = (layout.Enemies.Count + EnemiesPerRow - 1) / EnemiesPerRow;

        int cols = layout.Enemies.Count > 0
            ? Math.Max(vanillaCols, MonsterColumns)
            : Math.Max(vanillaCols, layout.BaseSlot + layout.Icons.Count);
        int rows = Math.Max(vanillaRows, layout.Rows) + enemyRows;

        int width = cols * layout.Cell;
        int height = rows * layout.Cell;

        int maxSize = MaxTextureSize(device);
        if (width > maxSize || height > maxSize)
        {
            layout.Failed = true;
            Mod98Plugin.LogError(
                $"atlas {id}: {width}x{height} exceeds the {maxSize}x{maxSize} texture limit; mod cells are skipped");
            return;
        }

        Texture2D? extended = null;

        try
        {
            var vanilla = new Color[result.Width * result.Height];
            result.GetData(vanilla);

            var pixels = new Color[width * height];

            for (int y = 0; y < result.Height; y++)
                Array.Copy(vanilla, y * result.Width, pixels, y * width, result.Width);

            // Icons are repeated on every row: the weapon atlas animates the evolved icon down the rows.
            for (int i = 0; i < layout.Icons.Count; i++)
            {
                SpriteImage icon = layout.Icons[i];
                int x0 = (layout.BaseSlot + i) * layout.Cell;

                for (int row = 0; row < rows; row++)
                    Blit(pixels, width, icon, x0, row * layout.Cell, layout.Cell, layout.Cell);
            }

            for (int i = 0; i < layout.Enemies.Count; i++)
            {
                SpriteImage enemy = layout.Enemies[i];
                int x0 = i % EnemiesPerRow * MonsterFrames * layout.Cell;
                int y0 = (vanillaRows + i / EnemiesPerRow) * layout.Cell;

                for (int frame = 0; frame < MonsterFrames; frame++)
                {
                    int srcX = enemy.Width >= layout.Cell * MonsterFrames ? frame * layout.Cell : 0;
                    Blit(pixels, width, enemy, srcX, 0, x0 + frame * layout.Cell, y0, layout.Cell, layout.Cell);
                }
            }

            extended = new Texture2D(device, width, height);
            extended.SetData(pixels);
        }
        catch (Exception e)
        {
            extended?.Dispose();
            layout.Failed = true;
            Mod98Plugin.LogError($"atlas {id}: building {width}x{height} failed, mod cells are skipped: {e.Message}");
            return;
        }

        // Published only after SetData succeeded: Built also stops every later attempt, and the enemy row
        // offset below is only true once the extension really happened.
        if (extended is null)
        {
            layout.Failed = true;
            return;
        }

        layout.Built = true;
        layout.EnemyRowStart = vanillaRows;

        try
        {
            var cache = AccessTools.FieldRefAccess<ResourceManager, Dictionary<SpriteID, Texture2D>>("_sprites");
            cache(ResourceManager.Instance)[id] = extended;
        }
        catch (Exception)
        {
            // Return the new texture even if the cache write failed.
        }

        Mod98Plugin.LogInfo(
            $"atlas {id} extended: {result.Width}x{result.Height} -> {width}x{height}, " +
            $"mod cells={layout.Icons.Count + layout.Enemies.Count}, {sw.Elapsed.TotalMilliseconds:F1} ms, " +
            $"{width * height * 4 / 1024 / 1024.0:F1} MB");

        result = extended;
    }

    /// <summary>
    /// Largest texture edge the device accepts. MonoGame 3.8.1 exposes no such property on GraphicsDevice, so
    /// this uses the profile guarantees; a texture the driver still rejects is caught by the build above.
    /// </summary>
    private static int MaxTextureSize(GraphicsDevice device) =>
        device.GraphicsProfile == GraphicsProfile.HiDef ? 4096 : 2048;

    private static void Blit(Color[] target, int targetWidth, SpriteImage image, int x0, int y0, int maxWidth, int maxHeight) =>
        Blit(target, targetWidth, image, 0, 0, x0, y0, maxWidth, maxHeight);

    private static void Blit(Color[] target, int targetWidth, SpriteImage image,
                             int srcX, int srcY, int x0, int y0, int width, int height)
    {
        int copyW = Math.Min(Math.Min(width, image.Width - srcX), image.Width);
        int copyH = Math.Min(Math.Min(height, image.Height - srcY), image.Height);

        for (int y = 0; y < copyH; y++)
        {
            int srcRow = (srcY + y) * image.Width + srcX;
            int dstRow = (y0 + y) * targetWidth + x0;

            for (int x = 0; x < copyW; x++)
            {
                Color c = image.Pixels[srcRow + x];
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
