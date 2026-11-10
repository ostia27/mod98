using System;
using System.Reflection;
using System.Runtime.CompilerServices;

using DesktopSurvivors.Managers;

namespace Mod98;

public static partial class Api
{
    /// <summary>Adds a cursor to the cursor menu and the CursorManager table.</summary>
    /// <returns>false when the definition is incomplete, uses a non-32x32 icon, or the cursor atlas is already built.</returns>
    /// <remarks>
    /// <see cref="CursorDefinition.Texture"/> is read relative to the calling mod's assembly.
    /// A helper that lives in another DLL calls <see cref="RegisterCursor(Assembly, CursorDefinition)"/> instead.
    /// </remarks>
    [MethodImpl(MethodImplOptions.NoInlining)] // otherwise GetCallingAssembly resolves to this assembly
    public static bool RegisterCursor(CursorDefinition cursor) =>
        RegisterCursor(Assembly.GetCallingAssembly(), cursor);

    /// <summary>Registers a cursor whose <see cref="CursorDefinition.Texture"/> belongs to <paramref name="owner"/>.</summary>
    /// <param name="owner">Assembly whose directory holds the texture.</param>
    /// <param name="cursor">Definition to register.</param>
    /// <returns>false when the definition is incomplete, uses a non-32x32 icon, or the cursor atlas is already built.</returns>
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
