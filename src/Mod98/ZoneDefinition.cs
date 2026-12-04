using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Core;
using Microsoft.Xna.Framework;

namespace Mod98;

public sealed class ZoneDefinition
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int SecondsPerRoom { get; set; } = 60;
    public List<EnemyTypes> EnemyTypes { get; set; } = new();
    public MusicPlayer.MusicID Music { get; set; } = MusicPlayer.MusicID.Grove;
    public ZoneManager.ZoneIDs ArtZone { get; set; } = ZoneManager.ZoneIDs.Grove;
    public ZoneCharacter.CharacterID Boss { get; set; } = ZoneCharacter.CharacterID.Milo;
    public Color[]? Pixels { get; set; }
    public string? Texture { get; set; }
    public ZoneManager.ZoneIDs ZoneID { get; internal set; } = (ZoneManager.ZoneIDs)(-1);
}
