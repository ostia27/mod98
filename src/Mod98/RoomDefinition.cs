using DesktopSurvivors.DesktopSurvivors.Managers;

namespace Mod98;

/// <summary>Describes a room type that <see cref="Api.RegisterRoom"/> adds to the weighted pool of a mod zone.</summary>
public sealed class RoomDefinition
{
    /// <summary>Mod-chosen identifier of the room, compared case-insensitively.</summary>
    public string Id { get; set; } = "";

    /// <summary>Zone the room is drawn in: an id registered with <see cref="Api.RegisterZone"/>.</summary>
    public string ZoneId { get; set; } = "";

    /// <summary>Room type placed in the zone: <c>RoomData.RoomType.Shop</c> or <c>RoomData.RoomType.Chance</c>.</summary>
    public RoomData.RoomType Type { get; set; }

    /// <summary>Relative chance of this room among the zone's registered rooms, at least 1.</summary>
    public int Weight { get; set; } = 1;
}
