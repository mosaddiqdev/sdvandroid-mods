using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using SObject = StardewValley.Object;

namespace RangeGuide;

/// <summary>One kind of range: what it is called, its colour, and the tiles it covers in a place.</summary>
internal sealed class Layer
{
    public required string Name { get; init; }
    public required Color Colour { get; init; }
    public required Func<ModConfig, bool> IsOn { get; init; }
    public required Action<ModConfig, bool> Set { get; init; }
    public required string Help { get; init; }
    public required Func<GameLocation, HashSet<Point>> Tiles { get; init; }

    private const string BeeHouse = "(BC)10";

    public static readonly Layer[] All =
    {
        new()
        {
            Name = "Sprinklers", Colour = new Color(60, 150, 255), IsOn = c => c.Sprinklers, Set = (c, v) => c.Sprinklers = v,
            Help = "The tiles each sprinkler waters, with any pressure nozzle already counted.",
            Tiles = location =>
            {
                var tiles = new HashSet<Point>();
                foreach (SObject obj in location.Objects.Values)
                {
                    if (!obj.IsSprinkler())
                        continue;
                    foreach (Vector2 tile in obj.GetSprinklerTiles())
                        tiles.Add(new Point((int)tile.X, (int)tile.Y));
                }
                return tiles;
            }
        },
        new()
        {
            Name = "Scarecrows", Colour = new Color(240, 170, 30), IsOn = c => c.Scarecrows, Set = (c, v) => c.Scarecrows = v,
            Help = "Crops this close to a scarecrow are safe from crows (a deluxe scarecrow reaches further). Shown on the main farm only, as crows come nowhere else.",
            Tiles = location =>
            {
                var tiles = new HashSet<Point>();
                // the game only sends crows to the main farm, so a scarecrow anywhere else does nothing
                if (location is not Farm)
                    return tiles;
                foreach (var pair in location.Objects.Pairs)
                {
                    if (!pair.Value.IsScarecrow())
                        continue;
                    int radius = pair.Value.GetRadiusForScarecrow();
                    int cx = (int)pair.Key.X, cy = (int)pair.Key.Y;
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        for (int dy = -radius; dy <= radius; dy++)
                        {
                            // the game counts a crop as safe when its distance is less than the radius
                            if (dx * dx + dy * dy < radius * radius)
                                tiles.Add(new Point(cx + dx, cy + dy));
                        }
                    }
                }
                return tiles;
            }
        },
        new()
        {
            Name = "Bee houses", Colour = new Color(230, 90, 190), IsOn = c => c.BeeHouses, Set = (c, v) => c.BeeHouses = v,
            Help = "The flowers a bee house looks for: 5 tiles away, counting steps up, down and sideways.",
            Tiles = location =>
            {
                var tiles = new HashSet<Point>();
                foreach (var pair in location.Objects.Pairs)
                {
                    if (pair.Value.QualifiedItemId != BeeHouse)
                        continue;
                    int cx = (int)pair.Key.X, cy = (int)pair.Key.Y;
                    for (int dx = -5; dx <= 5; dx++)
                    {
                        for (int dy = -5; dy <= 5; dy++)
                        {
                            if (Math.Abs(dx) + Math.Abs(dy) <= 5)
                                tiles.Add(new Point(cx + dx, cy + dy));
                        }
                    }
                }
                return tiles;
            }
        },
        new()
        {
            Name = "Junimo huts", Colour = new Color(80, 200, 90), IsOn = c => c.JunimoHuts, Set = (c, v) => c.JunimoHuts = v,
            Help = "The square of crops a Junimo hut's Junimos will harvest.",
            Tiles = location =>
            {
                var tiles = new HashSet<Point>();
                foreach (Building building in location.buildings)
                {
                    if (building is not JunimoHut hut)
                        continue;
                    int radius = hut.cropHarvestRadius;
                    // counted from the middle of the hut
                    int cx = hut.tileX.Value + 1, cy = hut.tileY.Value + 1;
                    for (int dx = -radius; dx <= radius; dx++)
                    {
                        for (int dy = -radius; dy <= radius; dy++)
                            tiles.Add(new Point(cx + dx, cy + dy));
                    }
                }
                return tiles;
            }
        }
    };
}
