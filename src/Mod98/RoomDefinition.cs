using DesktopSurvivors.DesktopSurvivors.Managers;

namespace Mod98;

public sealed class RoomDefinition
{
    public string Id { get; set; } = "";

    public string ZoneId { get; set; } = "";

    public RoomData.RoomType Type { get; set; }

    public int Weight { get; set; } = 1;
}
