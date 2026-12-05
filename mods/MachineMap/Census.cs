using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Delegates;
using StardewValley.Locations;
using StardewValley.TokenizableStrings;
using SObject = StardewValley.Object;

namespace MachineMap;

internal enum Scope { Here, Farm, Island, Everywhere }

internal enum Status { Ready, Working, Empty }

/// <summary>One machine and where it stands.</summary>
internal record Machine(string Id, string Name, string Place, Status Status, Point Tile);

/// <summary>All the machines of one kind, for the list.</summary>
internal class Kind
{
    public string Id = "";
    public string Name = "";
    public List<Machine> Machines = new();
    public int Count(Status status) => this.Machines.Count(m => m.Status == status);
}

/// <summary>Finds the machines. A machine is any object the game has machine rules for, so mods' machines count too.</summary>
internal static class Census
{
    public static IEnumerable<Machine> Scan(Scope scope)
    {
        var found = new List<Machine>();
        GameLocation? here = Game1.currentLocation;
        if (scope == Scope.Here)
        {
            if (here != null)
                Add(found, here, Labels());
            return found;
        }

        var labels = Labels();
        Utility.ForEachLocation(location =>
        {
            if (scope == Scope.Everywhere || (scope == Scope.Farm && OnFarm(location)) || (scope == Scope.Island && OnIsland(location)))
                Add(found, location, labels);
            return true;
        }, includeInteriors: true, includeGenerated: false);
        return found;
    }

    /// <summary>Only what's in the place you are in; this is cheap enough to ask a few times a second.</summary>
    public static List<Machine> Here()
    {
        var found = new List<Machine>();
        if (Game1.currentLocation != null)
            Add(found, Game1.currentLocation, new Dictionary<GameLocation, string>());
        return found;
    }

    public static List<Kind> Group(IEnumerable<Machine> machines) => machines
        .GroupBy(m => m.Id)
        .Select(g => new Kind { Id = g.Key, Name = g.First().Name, Machines = g.ToList() })
        .OrderByDescending(k => k.Machines.Count)
        .ThenBy(k => k.Name)
        .ToList();

    /// <summary>Whether you can visit the island yet, so players who can't never see a tab for it.</summary>
    public static bool IslandOpen => Game1.MasterPlayer.hasOrWillReceiveMail("willyBoatFixed");

    private static bool IsIslandPlace(GameLocation location) =>
        location.Name is "IslandWest" or "IslandFarmHouse" or "IslandFarmCave";

    private static bool OnIsland(GameLocation location) =>
        IsIslandPlace(location) || (location.GetParentLocation() is GameLocation parent && IsIslandPlace(parent));

    /// <summary>The main farm, and what is on it: its buildings, the farmhouse, the cellar and the greenhouse. Not the island.</summary>
    private static bool OnFarm(GameLocation location)
    {
        if (OnIsland(location))
            return false;
        bool Main(GameLocation l) => l.IsFarm || l.IsGreenhouse || l is FarmHouse || l is Cellar;
        return Main(location) || (location.GetParentLocation() is GameLocation parent && Main(parent));
    }

    private static void Add(List<Machine> into, GameLocation location, Dictionary<GameLocation, string> labels)
    {
        string place = labels.TryGetValue(location, out string? label) ? label : location.DisplayName ?? location.Name;
        foreach (SObject obj in location.objects.Values)
        {
            if (obj.GetMachineData() == null)
                continue;
            Status status = obj.readyForHarvest.Value || (obj.heldObject.Value != null && obj.MinutesUntilReady <= 0)
                ? Status.Ready
                : obj.MinutesUntilReady > 0 ? Status.Working : Status.Empty;
            into.Add(new Machine(obj.QualifiedItemId, obj.DisplayName, place, status, new Point((int)obj.TileLocation.X, (int)obj.TileLocation.Y)));
        }
    }

    /// <summary>Names for the insides of buildings ("Shed", "Barn"), as the game's own location names say little.</summary>
    private static Dictionary<GameLocation, string> Labels()
    {
        var labels = new Dictionary<GameLocation, string>();
        var seen = new Dictionary<string, int>();
        Utility.ForEachLocation(location =>
        {
            foreach (Building building in location.buildings)
            {
                GameLocation? inside = building.indoors.Value;
                if (inside == null)
                    continue;
                string name;
                try
                {
                    name = TokenParser.ParseText(building.GetData()?.Name) ?? building.buildingType.Value;
                }
                catch (Exception)
                {
                    name = building.buildingType.Value;
                }
                seen[name] = seen.GetValueOrDefault(name) + 1;
                labels[inside] = seen[name] > 1 ? $"{name} {seen[name]}" : name;
            }
            return true;
        }, includeInteriors: false, includeGenerated: false);
        return labels;
    }
}
