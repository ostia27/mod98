using System;
using System.Collections.Generic;
using System.IO;
using DesktopSurvivor.Managers;
using DesktopSurvivors.Behaviors.Weapons;
using DesktopSurvivors.Core;
using DesktopSurvivors.Items;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;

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

    internal static bool TryRegister(CursorDefinition? cursor, out string error)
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

        if (!Enum.IsDefined(typeof(ItemIDs), cursor.StartingWeapon) &&
            !ApiState.Instance.IsRegisteredWeapon(cursor.StartingWeapon))
        {
            error = $"StartingWeapon '{cursor.StartingWeapon}' is neither a vanilla ItemIDs value nor a registered custom weapon";
            return false;
        }


        int spriteIndex = IconAtlas.Register(SpriteID.Spr_UI_CursorIcons, cursor.Pixels, IconAtlas.CursorCell, IconAtlas.CursorCell);
        if (spriteIndex < 0)
        {
            error = "cursor atlas was already built, register cursors during Load()";
            return false;
        }

        cursor.SpriteIndex = spriteIndex;
        cursor.CursorType = (CursorManager.CursorType)nextCursorId++;
        definitions.Add(cursor);
        byType[cursor.CursorType] = cursor;

        CursorFileWriter.TryWrite(cursor.Title, cursor.Pixels, cursor.OriginX, cursor.OriginY);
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