using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Pathfinding;

namespace PathGuide;

/// <summary>Reads the routes the game worked out for every villager this morning.</summary>
internal static class Paths
{
    /// <summary>For each place, each tile a villager walks on today and how many villagers use it.</summary>
    public static Dictionary<string, Dictionary<Point, int>> Today(IMonitor log)
    {
        var result = new Dictionary<string, Dictionary<Point, int>>();

        Utility.ForEachVillager(npc =>
        {
            try
            {
                // one count per villager for each tile, however often they cross it
                var mine = new Dictionary<string, HashSet<Point>>();
                if (npc.Schedule != null)
                {
                    foreach (var description in npc.Schedule.Values)
                        Add(description, mine, log);
                }
                if (npc.DirectionsToNewLocation != null)
                    Add(npc.DirectionsToNewLocation, mine, log);

                foreach (var (place, tiles) in mine)
                {
                    if (!result.TryGetValue(place, out var counts))
                        result[place] = counts = new Dictionary<Point, int>();
                    foreach (Point tile in tiles)
                        counts[tile] = counts.TryGetValue(tile, out int n) ? n + 1 : 1;
                }
            }
            catch (Exception ex)
            {
                log.LogOnce($"Couldn't read the route of {npc?.Name}: {ex.Message}", LogLevel.Warn);
            }
            return true;
        });
        return result;
    }

    /// <summary>
    /// A route is one long list of tiles across every place the villager passes through. The tiles of one place are
    /// side by side, so a jump marks the door into the next place.
    /// </summary>
    private static void Add(SchedulePathDescription? description, Dictionary<string, HashSet<Point>> into, IMonitor log)
    {
        if (description?.route == null || description.route.Count == 0)
            return;

        var parts = new List<List<Point>>();
        List<Point>? part = null;
        Point previous = Point.Zero;
        foreach (Point tile in description.route)
        {
            if (part == null || Math.Abs(tile.X - previous.X) + Math.Abs(tile.Y - previous.Y) > 1)
                parts.Add(part = new List<Point>());
            part.Add(tile);
            previous = tile;
        }

        List<string> names = (description.locationNames?.ToList() ?? new List<string>());
        if (names.Count == 0 || parts.Count != names.Count)
        {
            // only trust a route whose places and parts line up; a wrong place would draw tiles where nobody walks
            if (parts.Count == 1 && description.targetLocationName != null)
                names = new List<string> { description.targetLocationName };
            else
            {
                log.LogOnce($"Skipped a route with {parts.Count} parts for {names.Count} places.", LogLevel.Debug);
                return;
            }
        }

        // which way round the game lists the places isn't written down, so the way where each part ends at the door to the next place wins
        if (names.Count > 1 && DoorScore(parts, names) < DoorScore(parts, Enumerable.Reverse(names).ToList()))
            names.Reverse();
        else if (names.Count > 1 && DoorScore(parts, names) == 0)
            return;

        for (int i = 0; i < parts.Count; i++)
        {
            if (!into.TryGetValue(names[i], out var set))
                into[names[i]] = set = new HashSet<Point>();
            foreach (Point tile in parts[i])
                set.Add(tile);
        }
    }

    /// <summary>How many parts end on the tile of the door which leads to the next place.</summary>
    private static int DoorScore(List<List<Point>> parts, List<string> names)
    {
        int score = 0;
        for (int i = 0; i + 1 < names.Count; i++)
        {
            GameLocation? here = Game1.getLocationFromName(names[i]);
            if (here == null)
                continue;
            Point door = here.getWarpPointTo(names[i + 1], null);
            if (door != Point.Zero && parts[i].Count > 0 && parts[i][^1] == door)
                score++;
        }
        return score;
    }
}
