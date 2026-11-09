using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

/// <summary>Describes a cursor added by <see cref="Api.RegisterCursor"/>.</summary>
public sealed class CursorDefinition
{
    /// <summary>Name shown in the cursor menu.</summary>
    public string Title { get; set; } = "";

    /// <summary>Line shown under the cursor stats.</summary>
    public string BonusDescription { get; set; } = "";

    /// <summary>Stats the player starts with; required.</summary>
    public PlayerStats Stats { get; set; } = null!;

    /// <summary>Vanilla weapon the cursor starts with.</summary>
    public ItemIDs StartingWeapon { get; set; } = ItemIDs.CDLauncher;

    /// <summary>32x32 icon pixels; required.</summary>
    public Color[]? Pixels { get; set; }

    /// <summary>Cursor hotspot X inside the icon.</summary>
    public int OriginX { get; set; } = 10;

    /// <summary>Cursor hotspot Y inside the icon.</summary>
    public int OriginY { get; set; } = 6;

    /// <summary>Value assigned in <c>CursorManager.CursorType</c>, or -1 before registration.</summary>
    public CursorManager.CursorType CursorType { get; internal set; } = (CursorManager.CursorType)(-1);

    internal int SpriteIndex { get; set; } = -1;
}
