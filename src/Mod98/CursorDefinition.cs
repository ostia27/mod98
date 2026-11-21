using System.Reflection;
using DesktopSurvivors.Behaviors.Player;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Items;
using Microsoft.Xna.Framework;

namespace Mod98;

public sealed class CursorDefinition
{
    public string Title { get; set; } = "";

    public string BonusDescription { get; set; } = "";

    public PlayerStats Stats { get; set; } = null!;

    public ItemIDs StartingWeapon { get; set; } = ItemIDs.CDLauncher;

    public Color[]? Pixels { get; set; }

    public string? Texture { get; set; }

    public int OriginX { get; set; } = 10;

    public int OriginY { get; set; } = 6;

    public CursorManager.CursorType CursorType { get; internal set; } = (CursorManager.CursorType)(-1);

    internal int SpriteIndex { get; set; } = -1;
}
