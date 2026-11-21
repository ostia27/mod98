using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using DesktopSurvivors.Managers;

namespace Mod98;

public static partial class Api
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool RegisterCursor(CursorDefinition cursor) =>
        RegisterCursor(Assembly.GetCallingAssembly(), cursor);

    public static bool RegisterCursor(Assembly owner, CursorDefinition cursor)
    {
        try
        {
            if (!CursorRegistry.TryRegister(cursor, owner, out string error))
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
