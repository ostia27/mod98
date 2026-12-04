using System;
using System.Collections.Generic;
using System.Diagnostics;
using DesktopSurvivors.Core;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Mod98;

internal static class IconAtlas
{
    internal const int MonsterCell = 48;

    internal const int WeaponCell = 36;

    internal const int PassiveCell = 32;

    internal const int CursorCell = 32;

    internal const int ZoneCell = 32;

    private const int CursorBaseSlot = 28;

    private const int ZoneBaseSlot = 16;

    internal const int MonsterFrames = 4;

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

        public bool Failed;

        public int EnemyRowStart = -1;
    }

    private readonly record struct SpriteImage(int Width, int Height, Color[] Pixels);

    private static readonly Dictionary<SpriteID, AtlasState> Atlases = new()
    {
        [SpriteID.Spr_UI_WeaponIcons] = new AtlasState { Cell = WeaponCell, Rows = 5, BaseSlot = 32 },

        [SpriteID.Spr_UI_PassiveIcons] = new AtlasState { Cell = PassiveCell, Rows = 1, BaseSlot = 32 },

        [SpriteID.Spr_UI_CursorIcons] = new AtlasState { Cell = CursorCell, BaseSlot = CursorBaseSlot },

        [SpriteID.Spr_UI_ZoneIcons] = new AtlasState { Cell = ZoneCell, Rows = 2, BaseSlot = ZoneBaseSlot },

        [SpriteID.Spr_Monsters_Normal] = new AtlasState { Cell = MonsterCell },
        [SpriteID.Spr_Monsters_Outlined] = new AtlasState { Cell = MonsterCell },
    };

    public static int Register(SpriteID atlasId, Color[] pixels, int width, int height)
    {
        AtlasState layout = Atlases[atlasId];

        if (layout.Built)
        {
            Mod98Plugin.LogError($"icon for {atlasId} rejected: the atlas was already built, register icons during Load()");
            return -1;
        }

        int slot = layout.BaseSlot + layout.Icons.Count;

        ArgumentNullException.ThrowIfNull(pixels);
        layout.Icons.Add(new SpriteImage(width, height, pixels));

        return slot;
    }

    public static int RegisterEnemy(Color[] pixels, int width, int height)
    {
        if (Atlases[SpriteID.Spr_Monsters_Normal].Built || Atlases[SpriteID.Spr_Monsters_Outlined].Built)
            return -1;

        foreach (SpriteID id in MonsterAtlases)
            Atlases[id].Enemies.Add(new SpriteImage(width, height, pixels));

        return Atlases[SpriteID.Spr_Monsters_Normal].Enemies.Count - 1;
    }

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

        layout.Built = true;
        layout.EnemyRowStart = vanillaRows;

        try
        {
            var cache = AccessTools.FieldRefAccess<ResourceManager, Dictionary<SpriteID, Texture2D>>("_sprites");
            cache(ResourceManager.Instance)[id] = extended;
        }
        catch (Exception)
        {
        }

        Mod98Plugin.LogInfo(
            $"atlas {id} extended: {result.Width}x{result.Height} -> {width}x{height}, " +
            $"mod cells={layout.Icons.Count + layout.Enemies.Count}, {sw.Elapsed.TotalMilliseconds:F1} ms, " +
            $"{width * height * 4 / 1024 / 1024.0:F1} MB");

        result = extended;
    }

    private static int MaxTextureSize(GraphicsDevice device) =>
        device.GraphicsProfile == GraphicsProfile.HiDef ? 4096 : 2048;

    private static void Blit(Color[] target, int targetWidth, SpriteImage image, int x0, int y0, int maxWidth, int maxHeight) =>
        Blit(target, targetWidth, image, 0, 0, x0, y0, maxWidth, maxHeight);

    internal static Color Premultiply(Color c)
    {
        if (c.A is > 0 and < 255)
        {
            c.R = (byte)(c.R * c.A / 255);
            c.G = (byte)(c.G * c.A / 255);
            c.B = (byte)(c.B * c.A / 255);
        }

        return c;
    }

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
                target[dstRow + x] = Premultiply(image.Pixels[srcRow + x]);
        }
    }
}
