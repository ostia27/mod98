using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using DesktopSurvivor.Managers;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors.Items;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Cursor definitions and the CursorData objects the game reads.</summary>
internal static class CursorRegistry
{
    private const int FirstCursorId = 100;
    private const int MaxCursors = 3;

    private static readonly List<CursorDefinition> definitions = new();
    private static readonly Dictionary<CursorManager.CursorType, CursorDefinition> byType = new();
    private static readonly HashSet<CursorManager.CursorType> weaponWarned = new();
    private static readonly HashSet<string> reservedTitles = new(StringComparer.OrdinalIgnoreCase);

    private static int nextCursorId = FirstCursorId;

    static CursorRegistry()
    {
        foreach (string name in Enum.GetNames(typeof(CursorManager.CursorType)))
            reservedTitles.Add(name);

        reservedTitles.Add("Default");
        reservedTitles.Add("Hand");
        reservedTitles.Add("SizeNWSE");
        reservedTitles.Add("SizeNESW");
    }

    internal static IReadOnlyList<CursorDefinition> Definitions => definitions;

    internal static bool HasCustom => definitions.Count > 0;

    internal static bool IsCustom(CursorManager.CursorType type) => byType.ContainsKey(type);

    /// <summary>
    /// Validates the definition, resolves its icon from <see cref="CursorDefinition.Pixels"/> or
    /// <see cref="CursorDefinition.Texture"/>, and adds it under a fresh CursorType.
    /// </summary>
    /// <param name="cursor">Definition to register.</param>
    /// <param name="owner">Assembly whose directory holds the texture; only needed when the texture is set.</param>
    /// <param name="error">Reason of the rejection, empty on success.</param>
    internal static bool TryRegister(CursorDefinition? cursor, Assembly? owner, out string error)
    {
        error = "";

        if (cursor is null)
        {
            error = "cursor is null";
            return false;
        }

        if (definitions.Count >= MaxCursors)
        {
            error = $"at most {MaxCursors} mod cursors are supported";
            return false;
        }

        if (cursor.CursorType != (CursorManager.CursorType)(-1) || definitions.Contains(cursor))
        {
            error = "this CursorDefinition is already registered";
            return false;
        }

        if (string.IsNullOrWhiteSpace(cursor.Title))
        {
            error = "Title is empty";
            return false;
        }

        if (cursor.Title.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            error = $"Title '{cursor.Title}' contains characters that cannot be used in a file name";
            return false;
        }

        if (reservedTitles.Contains(cursor.Title))
        {
            error = $"Title '{cursor.Title}' is reserved by the game";
            return false;
        }

        foreach (CursorDefinition existing in definitions)
        {
            if (string.Equals(existing.Title, cursor.Title, StringComparison.OrdinalIgnoreCase))
            {
                error = $"a cursor titled '{cursor.Title}' is already registered";
                return false;
            }
        }

        if (cursor.Stats is null)
        {
            error = "Stats is null";
            return false;
        }

        if (!TryResolvePixels(cursor, owner, out Color[] pixels, out error))
            return false;

        if (!Enum.IsDefined(typeof(ItemIDs), cursor.StartingWeapon) &&
            !ApiState.Instance.IsRegisteredWeapon(cursor.StartingWeapon))
        {
            error = $"StartingWeapon '{cursor.StartingWeapon}' is neither a vanilla ItemIDs value nor a registered custom weapon";
            return false;
        }


        int spriteIndex = IconAtlas.Register(SpriteID.Spr_UI_CursorIcons, pixels, IconAtlas.CursorCell, IconAtlas.CursorCell);
        if (spriteIndex < 0)
        {
            error = "cursor atlas was already built, register cursors during Load()";
            return false;
        }

        cursor.SpriteIndex = spriteIndex;
        cursor.CursorType = (CursorManager.CursorType)nextCursorId++;
        definitions.Add(cursor);
        byType[cursor.CursorType] = cursor;

        // Pixels loaded from Texture are committed only now, and the .cur file is written after that.
        cursor.Pixels = pixels;
        CursorFileWriter.TryWrite(cursor.Title, pixels, cursor.OriginX, cursor.OriginY);
        return true;
    }

    /// <summary>
    /// Pixels from <see cref="CursorDefinition.Pixels"/>, or the 32x32 PNG at <see cref="CursorDefinition.Texture"/>
    /// loaded relative to <paramref name="owner"/>. The definition is not modified here: a rejected registration
    /// leaves it untouched.
    /// </summary>
    /// <param name="cursor">Definition whose icon is resolved.</param>
    /// <param name="owner">Assembly whose directory holds the texture.</param>
    /// <param name="pixels">Pixels the atlas and the .cur writer consume.</param>
    /// <param name="error">Reason of the failure, empty on success.</param>
    private static bool TryResolvePixels(
        CursorDefinition cursor,
        Assembly? owner,
        out Color[] pixels,
        out string error)
    {
        pixels = Array.Empty<Color>();
        error = "";

        bool hasTexture = !string.IsNullOrWhiteSpace(cursor.Texture);

        if (hasTexture && cursor.Pixels is not null)
        {
            error = $"cursor '{cursor.Title}': Pixels and Texture are both set, use one";
            return false;
        }

        if (!hasTexture)
        {
            if (cursor.Pixels is null)
            {
                error = "Pixels is null";
                return false;
            }

            if (cursor.Pixels.LongLength != IconAtlas.CursorCell * IconAtlas.CursorCell)
            {
                error = $"{cursor.Pixels.LongLength} pixels given, 32x32 expected";
                return false;
            }

            pixels = cursor.Pixels;
            return true;
        }

        if (owner is null)
        {
            error = $"cursor '{cursor.Title}': Texture needs the owning mod assembly, " +
                    $"use {nameof(Api.RegisterCursor)}(owner, cursor)";
            return false;
        }

        string texture = cursor.Texture!;
        string path = Path.HasExtension(texture) ? texture : texture + ".png";

        // LoadPixels resolves the path next to the owner DLL and logs a missing or undecodable file itself.
        Color[]? loaded = Api.LoadPixels(owner, path, out int width, out int height);
        if (loaded is null)
        {
            error = $"cursor '{cursor.Title}': texture '{path}' could not be loaded";
            return false;
        }

        int cell = IconAtlas.CursorCell;

        if (width != cell || height != cell)
        {
            error = $"cursor '{cursor.Title}': texture '{path}' is {width}x{height}, {cell}x{cell} expected";
            return false;
        }

        pixels = loaded;
        return true;
    }

    internal static void Apply(CursorManager manager)
    {
        if (manager.allCursorData is null)
            return;

        foreach (CursorDefinition cursor in definitions)
        {
            manager.allCursorData[cursor.CursorType] = CreateData(cursor);
            try
            {
                GoldenCursorManager.Instance.GoldenCursorAmounts[cursor.CursorType] = 0;
            }
            catch (Exception)
            {
                // The golden cursor page is optional; the cursor still works without an entry.
            }

        }
    }

    private static CursorData CreateData(CursorDefinition cursor)
    {
        ItemIDs weapon = cursor.StartingWeapon;
        return new CursorData
        {
            CursorType = cursor.CursorType,
            cursorTitle = cursor.Title,
            bonusDescription = cursor.BonusDescription,
            cursorStats = cursor.Stats!,
            startingWeapon = weapon,
            spriteIndex = cursor.SpriteIndex,
            spriteFrames = 1,
            originX = cursor.OriginX,
            originY = cursor.OriginY,
        };
    }
}
