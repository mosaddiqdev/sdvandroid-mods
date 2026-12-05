using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace ChestPocket;

/// <summary>Move bag items into chests which already hold them.</summary>
internal static class Deposit
{
    public const string ReachHere = "This place";
    public const string ReachEverywhere = "Everywhere";

    private const int ToolbarRow = 12;

    /// <summary>Why a bag item stayed, most worth telling the player first.</summary>
    private enum Stayed { InHand, InToolbar, Elsewhere, Hidden, Busy, OtherQuality, NoMatch }

    public static void Run(ModConfig config, IMonitor monitor)
    {
        Farmer who = Game1.player;
        bool everywhere = config.DepositReach == ReachEverywhere;
        var all = Targets();   // including ones out of reach, to explain why something stayed
        var open = all.Where(p => (everywhere || p.Here) && !p.Hidden && !p.Busy).ToList();
        if (all.Count == 0)
        {
            Game1.showRedMessage("You don't have any chests yet.");
            return;
        }
        monitor.Log($"Quick stash in {Game1.currentLocation.Name}: {open.Count} of {all.Count} chests in reach ({config.DepositReach}).");

        int moved = 0, leftOver = 0;
        var used = new HashSet<Chest>();
        var kinds = new HashSet<string>();   // what moved, to picture it in the message
        Item? sample = null;
        var stayed = new List<(Item Item, Stayed Why)>();
        for (int slot = 0; slot < who.Items.Count; slot++)
        {
            Item? item = who.Items[slot];
            if (item == null || !CanGo(item) || Locks.IsLocked(slot))
                continue;

            if ((config.DepositKeepHeld && slot == who.CurrentToolIndex) || (config.DepositKeepToolbar && slot < ToolbarRow))
            {
                if (open.Any(p => Holds(p, item, who).Any > 0))
                    stayed.Add((item, slot == who.CurrentToolIndex && config.DepositKeepHeld ? Stayed.InHand : Stayed.InToolbar));
                continue;
            }

            var ranked = new List<(Target Target, Rank Rank)>();
            foreach (Target target in open)
            {
                var (amount, stackable) = Holds(target, item, who);
                if (!config.DepositAnyQuality)
                    amount = stackable;
                if (amount > 0)
                    ranked.Add((target, new Rank(stackable > 0, target.Entry.Favorite, target.Entry.Order, amount, target.Here, target.Distance)));
            }
            if (ranked.Count == 0)
            {
                stayed.Add((item, WhyNot(item, who, all, open)));
                continue;
            }
            ranked.Sort((a, b) => Rank.Compare(a.Rank, b.Rank));
            Item picture = item.getOne();

            foreach (var (target, _) in ranked)
            {
                int before = item.Stack;
                // the game's own way of adding: tops up stacks, then uses a free slot, and hands back what didn't fit
                Item? left = target.Chest.addItem(item);
                int count = left == null ? before : before - left.Stack;
                if (count > 0)
                {
                    moved += count;
                    used.Add(target.Chest);
                    kinds.Add(item.QualifiedItemId);
                    sample ??= picture;
                    monitor.Log($"Quick stash: {count} x {item.Name} (quality {item.Quality}) -> {target.Entry.Name} ({target.Entry.Place})");
                }
                if (left == null)
                {
                    who.Items[slot] = null;   // keep the slot, so nothing else in the bag shifts
                    break;
                }
            }

            if (who.Items[slot] is Item rest)
            {
                leftOver += rest.Stack;
                monitor.Log($"Quick stash: {rest.Stack} x {rest.Name} stayed, its {ranked.Count} matching chest(s) are full.");
            }
        }

        foreach (var (item, why) in stayed)
            monitor.Log($"Quick stash: {item.Name} (quality {item.Quality}) stayed: {why}.");

        if (moved > 0)
        {
            Game1.playSound("Ship");
            string full = leftOver > 0 ? $" {leftOver} wouldn't fit." : "";
            var message = new HUDMessage($"Stashed {moved} item{(moved == 1 ? "" : "s")} in {used.Count} chest{(used.Count == 1 ? "" : "s")}.{full}")
            {
                // one kind of item shows itself; a mix shows a chest
                messageSubject = kinds.Count == 1 ? sample : ItemRegistry.Create("(BC)130")
            };
            Game1.addHUDMessage(message);
        }
        else if (leftOver > 0)
            Game1.showRedMessage("Your matching chests are full.");
        else
            Game1.showRedMessage(Explain(stayed));
    }

    /// <summary>Say why nothing moved, naming the most useful case.</summary>
    private static string Explain(List<(Item Item, Stayed Why)> stayed)
    {
        if (stayed.Count == 0)
            return "Nothing in your bag matches a chest.";

        var (item, why) = stayed.OrderBy(p => p.Why).First();
        string name = item.DisplayName;
        return why switch
        {
            Stayed.InHand => $"{name} is in your hand, so it stayed.",
            Stayed.InToolbar => $"{name} is in your toolbar, so it stayed.",
            Stayed.Elsewhere => $"The chest with {name} is somewhere else.",
            Stayed.Hidden => $"The chest with {name} is hidden.",
            Stayed.Busy => $"A friend has the chest with {name} open.",
            Stayed.OtherQuality => $"Your chests have {name} in another quality only.",
            _ => "Nothing in your bag matches a chest."
        };
    }

    private static Stayed WhyNot(Item item, Farmer who, List<Target> all, List<Target> open)
    {
        if (open.Any(p => Holds(p, item, who).Any > 0))
            return Stayed.OtherQuality;   // only possible with "Mix qualities" off

        var holding = all.Where(p => Holds(p, item, who).Any > 0).ToList();
        if (holding.Count == 0)
            return Stayed.NoMatch;
        if (holding.Any(p => p.Hidden))
            return Stayed.Hidden;
        return holding.Any(p => p.Busy) ? Stayed.Busy : Stayed.Elsewhere;
    }

    private record Target(ChestEntry Entry, Chest Chest, bool Here, float Distance, bool Hidden, bool Busy);

    private static List<Target> Targets()
    {
        GameLocation current = Game1.currentLocation;
        // every Junimo chest shares one inventory, so any of them counts
        bool junimoHere = current.Objects.Values.Any(p => p is Chest { SpecialChestType: Chest.SpecialChestTypes.JunimoChest });

        var targets = new List<Target>();
        foreach (ChestEntry entry in ChestIndex.Find())
        {
            if (entry.Storage is not Chest chest)
                continue;

            bool junimo = chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest;
            bool here = entry.Location == current || (junimo && junimoHere);
            float distance = entry.Location == current ? Vector2.Distance(Game1.player.Tile, chest.TileLocation) : 0;
            targets.Add(new Target(entry, chest, here, distance, entry.Hidden, entry.InUse()));
        }
        return targets;
    }

    /// <summary>Whether a bag item may ever be moved.</summary>
    private static bool CanGo(Item item) =>
        item is not Tool && !item.specialItem && item is not SObject { questItem.Value: true } && item.canBeTrashed();

    /// <summary>How many of an item a chest holds, at any quality and at a quality which can share a stack.</summary>
    private static (int Any, int Stackable) Holds(Target target, Item item, Farmer who)
    {
        int any = 0, stackable = 0;
        foreach (Item? other in target.Chest.GetItemsForPlayer(who.UniqueMultiplayerID))
        {
            if (other == null || !SameThing(item, other))
                continue;
            any += other.Stack;
            if (other.Quality == item.Quality)
                stackable += other.Stack;
        }
        return (any, stackable);
    }

    /// <summary>
    /// The same item, ignoring quality and colour (tulips of every colour belong together). Flavoured goods stay apart:
    /// each fruit's wine and each fish's roe has its own name and source.
    /// </summary>
    private static bool SameThing(Item a, Item b) =>
        a.QualifiedItemId == b.QualifiedItemId
        && a.Name == b.Name
        && (a as SObject)?.preservedParentSheetIndex.Value == (b as SObject)?.preservedParentSheetIndex.Value;
}
