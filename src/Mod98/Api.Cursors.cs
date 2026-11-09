using System;
using DesktopSurvivors.Managers;

namespace Mod98;

public static partial class Api
{
    /// <summary>Adds a cursor to the cursor menu and the CursorManager table.</summary>
    /// <returns>false when the definition is incomplete, uses a non-32x32 icon, or the cursor atlas is already built.</returns>
    public static bool RegisterCursor(CursorDefinition cursor)
    {
        try
        {
            if (!CursorRegistry.TryRegister(cursor, out string error))
            {
                LogError($"{nameof(RegisterCursor)}: {error}");
                return false;
            }

            LogInfo($"cursor '{cursor.Title}' registered as CursorType {(int)cursor.CursorType}");
            return true;
        }
        catch (Exception e)
        {
            LogError($"{nameof(RegisterCursor)}('{cursor?.Title}') failed: {e}");
            return false;
        }
    }
}
