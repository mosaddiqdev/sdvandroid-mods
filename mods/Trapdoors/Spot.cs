using System.Collections.Generic;

namespace Trapdoors;

/// <summary>One trapdoor: the place it is in and the tile it is on. You arrive on the same tile.</summary>
public class Spot
{
    public string Location { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }

    private static readonly Dictionary<string, string> Names = new()
    {
        ["Farm"] = "Farm", ["BusStop"] = "Bus Stop", ["Town"] = "Town", ["Mountain"] = "Mountain",
        ["Backwoods"] = "Backwoods", ["Forest"] = "Cindersap Forest", ["Woods"] = "Secret Woods",
        ["Railroad"] = "Railroad", ["Beach"] = "Beach", ["Desert"] = "Calico Desert",
        ["IslandSouth"] = "Island South", ["IslandWest"] = "Island West",
        ["IslandNorth"] = "Island North", ["IslandEast"] = "Island East",
        ["Greenhouse"] = "Greenhouse", ["FarmCave"] = "Farm Cave", ["Mine"] = "Mines",
        ["SkullCave"] = "Skull Cavern", ["WizardHouse"] = "Wizard's Tower", ["Sewer"] = "Sewers",
        ["WitchSwamp"] = "Witch's Swamp", ["Club"] = "Casino",
    };

    public string DisplayName => Pretty(this.Location);

    public static string Pretty(string location) => Names.TryGetValue(location, out string? n) ? n : location;
}
