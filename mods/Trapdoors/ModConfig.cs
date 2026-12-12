namespace Trapdoors;

public class ModConfig
{
    /// <summary>The Edit button on the game screen. Tap it to put trapdoors where you stand.</summary>
    public bool ShowEditButton { get; set; } = true;

    /// <summary>Where a trapdoor may be put. Names as the game calls them, separated by commas.</summary>
    public string AllowedPlaces { get; set; } = "Farm, BusStop, Town, Mountain, Backwoods, Forest, Woods, Railroad, Beach, Desert, IslandSouth, IslandWest, IslandNorth, IslandEast";

    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 70;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;
}
