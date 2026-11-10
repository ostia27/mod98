using System.Collections.Generic;
using DesktopSurvivors.Behaviors.Environment;
using DesktopSurvivors.GameObjects.Factories;
using DesktopSurvivors.Managers;
using DesktopSurvivors98.Shared.Core;

namespace Mod98;

/// <summary>Describes a dungeon zone that <see cref="Api.RegisterZone"/> adds to the game's zone table.</summary>
public sealed class ZoneDefinition
{
    /// <summary>Mod-chosen identifier of the zone, compared case-insensitively.</summary>
    public string Id { get; set; } = "";

    /// <summary>Zone name shown in the loading window and the results screen.</summary>
    public string Title { get; set; } = "";

    /// <summary>Zone flavour text, displayed only by the vanilla zone stats view, which never lists mod zones.</summary>
    public string Description { get; set; } = "";

    /// <summary>Copied into <c>ZoneData.secondsPerRoom</c>, which the current game build never reads.</summary>
    public int SecondsPerRoom { get; set; } = 60;

    /// <summary>Enemies that spawn in the zone: vanilla values or ids registered with <see cref="Api.RegisterEnemy(EnemyDefinition)"/>; at least one valid value is required.</summary>
    public List<EnemyTypes> EnemyTypes { get; set; } = new();

    /// <summary>Vanilla track played in the zone; <see cref="Api.RegisterZoneMusic(string, string, string)"/> replaces it with custom OGG files.</summary>
    public MusicPlayer.MusicID Music { get; set; }

    /// <summary>Vanilla dungeon whose walls, doors, furniture and wallpaper the zone reuses.</summary>
    public ZoneManager.ZoneIDs ArtZone { get; set; }

    /// <summary>Vanilla character fought in the zone's boss rooms.</summary>
    public ZoneCharacter.CharacterID Boss { get; set; }

    /// <summary>Value the zone received in <c>ZoneManager.ZoneIDs</c>, or -1 before registration.</summary>
    public ZoneManager.ZoneIDs ZoneID { get; internal set; } = (ZoneManager.ZoneIDs)(-1);
}
