using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;

namespace WalnutRecount;

/// <summary>One thing you can find or finish, worth <see cref="Value"/> walnuts.</summary>
internal sealed class Part
{
    public required string Label { get; init; }
    public required int Value { get; init; }
    public required int Found { get; init; }
    public string? Key { get; init; }   // the game's name for a one-off spot
    public bool Done => this.Found >= this.Value;
}

/// <summary>A way to get walnuts: one source, or a few spots which belong together.</summary>
internal sealed class Way
{
    public required string Area { get; init; }
    public required string Name { get; init; }
    public required string Hint { get; init; }
    public required List<Part> Parts { get; init; }

    public int Total => this.Parts.Sum(p => p.Value);
    public int Found => this.Parts.Sum(p => Math.Min(p.Value, p.Found));
    public bool Done => this.Found >= this.Total;
}

/// <summary>
/// Every golden walnut in the game and whether it has been found. The game keeps a list of the one-off spots found and a
/// count for the ones which can repeat; Leo's parrot hints are read from the same two places. The values below add up to 130.
/// </summary>
internal static class Walnuts
{
    public const int Total = 130;

    public static readonly string[] Areas = { "Anywhere", "East Island", "West Island", "North Island", "Volcano", "South Island" };

    private static bool Has(string key) => Game1.player.team.collectedNutTracker.Contains(key);

    private static int Drops(string key) => Game1.player.team.GetDroppedLimitedNutCount(key);

    // one-off spot
    private static Part Spot(string label, string key, int value = 1) =>
        new() { Label = label, Value = value, Found = Has(key) ? value : 0, Key = key };

    // a spot named by the tile in its key, like "Bush_IslandWest_104_3"
    private static Part Tile(string key)
    {
        string[] p = key.Split('_');
        string kind = p[0] == "Buried" ? "Dig spot" : "Bush";
        return Spot($"{kind} at tile {p[^2]}, {p[^1]}", key);
    }

    // repeatable: counted, up to a limit
    private static Part Counted(string label, string key, int limit) =>
        new() { Label = label, Value = limit, Found = Math.Min(limit, Drops(key)) };

    private static Part Flag(string label, bool done, int value = 1) =>
        new() { Label = label, Value = value, Found = done ? value : 0 };

    private static Way Make(string area, string name, string hint, params Part[] parts) =>
        new() { Area = area, Name = name, Hint = hint, Parts = parts.ToList() };

    private static Way One(string area, string name, string hint, Part part) => Make(area, name, hint, part);

    public static List<Way> Build()
    {
        string[] any = { Areas[0] }, east = { Areas[1] }, west = { Areas[2] }, north = { Areas[3] }, volcano = { Areas[4] }, south = { Areas[5] };
        string A(string[] a) => a[0];

        bool birdie = Game1.MasterPlayer.hasOrWillReceiveMail("gotBirdieReward");

        return new List<Way>
        {
            // anywhere
            One(A(any), "Golden coconut", "The first golden coconut Clint cracks open.",
                Flag("Golden coconut cracked", Game1.netWorldState.Value.GoldenCoconutCracked)),
            One(A(any), "Fishing", "Fish anywhere on Ginger Island. It comes at random, up to 5.",
                Counted("Walnuts fished up", "IslandFishing", 5)),

            // east
            One(A(east), "Banana altar", "Put a banana on the altar by Leo's stairs.", Spot("Banana altar", "BananaShrine", 3)),
            One(A(east), "Gem birds puzzle", "Finish the puzzle at the shrine.", Spot("Gem birds puzzle", "IslandShrinePuzzle", 5)),
            One(A(east), "Tree in Leo's hut", "Hit the tree with an axe.", Spot("Tree in Leo's hut", "TreeNut")),
            One(A(east), "Bush on the path to Leo's hut", "A hidden bush on the jungle path.", Tile("Bush_IslandEast_17_37")),
            One(A(east), "Bush by the gem birds shrine", "A hidden bush near the shrine.", Tile("Bush_IslandShrine_23_34")),

            // west
            One(A(west), "Farm crops", "Grow crops on the island farm. It comes at random, up to 5.", Counted("Walnuts from crops", "IslandFarming", 5)),
            Make(A(west), "Gourmand frog", "Give the frog what it asks for, in order.",
                Spot("Melon", "IslandGourmand1", 5), Spot("Wheat", "IslandGourmand2", 5), Spot("Garlic", "IslandGourmand3", 5)),
            One(A(west), "Mussel nodes", "Break mussel nodes. It comes at random, up to 5.", Counted("Walnuts from mussel nodes", "MusselStone", 5)),
            One(A(west), "Birdie's quest", "The reward for Birdie's quest.", Flag("Quest reward", birdie, 5)),
            One(A(west), "Simon Says puzzle", "The cave north of the Tiger Slime Grove.", Spot("Simon Says puzzle", "IslandWestCavePuzzle", 3)),
            One(A(west), "Mole", "Trap the mole in one hole, then hit it.", Spot("Mole", "SandDuggy")),
            One(A(west), "Tiger slimes", "Kill slimes in the Tiger Slime Grove.", Counted("Walnut from slimes", "TigerSlimeNut", 1)),
            Make(A(west), "Journal scraps (west)", "Read the scraps, then dig where they point.",
                Counted("Dig for scrap #4", "Island_W_BuriedTreasureNut", 1), Counted("Dig for scrap #6", "Island_W_BuriedTreasureNut2", 1)),
            Make(A(west), "Dig spots", "Hidden spots in the sand and grass.",
                new[] { "Buried_IslandWest_21_81", "Buried_IslandWest_62_76", "Buried_IslandWest_39_24", "Buried_IslandWest_88_14", "Buried_IslandWest_43_74", "Buried_IslandWest_30_75" }.Select(Tile).ToArray()),
            Make(A(west), "Hidden bushes", "Bushes you can only reach by hidden paths or by shaking.",
                new[] { "Bush_IslandWest_104_3", "Bush_IslandWest_31_24", "Bush_IslandWest_38_56", "Bush_IslandWest_75_29", "Bush_IslandWest_64_30", "Bush_IslandWest_54_18", "Bush_IslandWest_25_30", "Bush_IslandWest_15_3" }.Select(Tile).ToArray()),
            One(A(west), "Bush in the shipwreck", "A hidden bush at the wreck.", Tile("Bush_CaptainRoom_2_4")),

            // north
            Make(A(north), "Island Field Office", "Donate and restore at the field office.",
                Spot("Large animal collection", "IslandCenterSkeletonRestored", 6), Spot("Snake collection", "IslandSnakeRestored", 3),
                Spot("Mummified bat", "IslandBatRestored"), Spot("Mummified frog", "IslandFrogRestored"),
                Spot("Island survey, first answer", "IslandLeftPlantRestored"), Spot("Island survey, second answer", "IslandRightPlantRestored")),
            Make(A(north), "Dig spots", "Hidden spots in the sand and grass.",
                new[] { "Buried_IslandNorth_19_39", "Buried_IslandNorth_19_13", "Buried_IslandNorth_57_79", "Buried_IslandNorth_54_21", "Buried_IslandNorth_42_77", "Buried_IslandNorth_62_54", "Buried_IslandNorth_26_81" }.Select(Tile).ToArray()),
            Make(A(north), "Hidden bushes", "Bushes you can only reach by hidden paths.",
                new[] { "Bush_IslandNorth_4_42", "Bush_IslandNorth_45_38", "Bush_IslandNorth_47_40", "Bush_IslandNorth_20_26", "Bush_IslandNorth_9_84", "Bush_IslandNorth_56_27", "Bush_IslandSouth_31_5" }.Select(Tile).ToArray()),

            // volcano
            Make(A(volcano), "Lava river bushes", "Past the lava river west of the volcano; use a watering can.",
                Tile("Bush_IslandNorth_13_33"), Tile("Bush_IslandNorth_5_30")),
            One(A(volcano), "Tree by the entrance", "Shoot the walnut out of the tree with a slingshot.", Spot("Tree walnut", "TreeNutShot")),
            One(A(volcano), "Journal scrap (volcano)", "Read the scrap, then dig where it points.", Counted("Dig for scrap #10", "Island_N_BuriedTreasureNut", 1)),
            Make(A(volcano), "Volcano dungeon", "Walnuts drop inside the dungeon, 17 in all.",
                Counted("Treasure chests", "VolcanoNormalChest", 1), Counted("Rare treasure chests", "VolcanoRareChest", 1),
                Counted("Barrels and crates", "VolcanoBarrel", 5), Counted("Mining", "VolcanoMining", 5), Counted("Monsters", "VolcanoMonsterDrop", 5)),
            Make(A(volcano), "Forge plants", "Hidden bushes at the forge.", Tile("Bush_Caldera_28_36"), Tile("Bush_Caldera_9_34")),

            // south
            One(A(south), "Mermaid puzzle", "Play the flutes for the mermaids.", Spot("Mermaid puzzle", "Mermaid", 5)),
            One(A(south), "Pirate Cove darts", "Win at darts. It comes up to 3 times.", Counted("Walnuts from darts", "Darts", 3)),
            One(A(south), "Tide pool fishing", "Fish in the tide pool.", Spot("Tide pool", "StardropPool")),
            Make(A(south), "Dig spots", "Hidden spots, open once the resort is built.",
                Tile("Buried_IslandSouthEastCave_36_26"), Tile("Buried_IslandSouthEast_25_17"))
        };
    }

    /// <summary>A bush or dig spot nobody has found yet, on a named map.</summary>
    internal readonly record struct Marker(string Location, int X, int Y);

    /// <summary>The unfound bushes and dig spots which are in the given place. Their keys read like "Bush_IslandWest_104_3".</summary>
    public static List<Marker> UnfoundSpots(string location)
    {
        var spots = new List<Marker>();
        foreach (Way way in Build())
        {
            foreach (Part part in way.Parts)
            {
                if (part.Done || part.Key == null)
                    continue;
                string[] p = part.Key.Split('_');
                if (p.Length < 4 || (p[0] != "Bush" && p[0] != "Buried"))
                    continue;
                string place = string.Join("_", p.Skip(1).Take(p.Length - 3));
                if (place == location && int.TryParse(p[^2], out int x) && int.TryParse(p[^1], out int y))
                    spots.Add(new Marker(place, x, y));
            }
        }
        return spots;
    }

    public static int FoundTotal(IEnumerable<Way> ways) => ways.Sum(w => w.Found);
}
