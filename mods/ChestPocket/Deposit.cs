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

    public static void Run(ModConfig config, IMonitor monitor)
    {
        Farmer who = Game1.player;
        var targets = Targets(config.DepositReach == ReachEverywhere);
        if (targets.Count == 0)
        {
            Game1.showRedMessage(config.DepositReach == ReachEverywhere ? "You don't have any chests yet." : "No chests around here.");
            return;
        }

        int moved = 0, leftOver = 0;
        var used = new HashSet<Chest>();
        var kinds = new HashSet<string>();   // what moved, to picture it in the message
        Item? sample = null;
        for (int slot = 0; slot < who.Items.Count; slot++)
        {
            Item? item = who.Items[slot];
            if (item == null || !CanGo(item, slot, who, config))
                continue;

            var ranked = new List<(Target Target, Rank Rank)>();
            foreach (Target target in targets)
            {
                if (RankFor(target, item, who, config.DepositAnyQuality) is Rank rank)
                    ranked.Add((target, rank));
            }
            if (ranked.Count == 0)
                continue;   // nothing holds it, so it stays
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
                    monitor.Log($"Quick stash: {count} x {item.Name} -> {target.Entry.Name} ({target.Entry.Place})");
                }
                if (left == null)
                {
                    who.Items[slot] = null;   // keep the slot, so nothing else in the bag shifts
                    break;
                }
            }

            if (who.Items[slot] is Item rest)
                leftOver += rest.Stack;
        }

        string full = leftOver > 0 ? $" {leftOver} wouldn't fit." : "";
        if (moved > 0)
        {
            Game1.playSound("Ship");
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
            Game1.showRedMessage("Nothing in your bag matches a chest.");
    }

    private record Target(ChestEntry Entry, Chest Chest, bool Here, float Distance);

    private static List<Target> Targets(bool everywhere)
    {
        GameLocation current = Game1.currentLocation;
        // every Junimo chest shares one inventory, so any of them counts
        bool junimoHere = current.Objects.Values.Any(p => p is Chest { SpecialChestType: Chest.SpecialChestTypes.JunimoChest });

        var targets = new List<Target>();
        foreach (ChestEntry entry in ChestIndex.Find())
        {
            // hidden chests are left alone; so are chests another player has open
            if (entry.Storage is not Chest chest || entry.Hidden || entry.InUse())
                continue;

            bool junimo = chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest;
            bool here = entry.Location == current || (junimo && junimoHere);
            if (!here && !everywhere)
                continue;

            float distance = entry.Location == current ? Vector2.Distance(Game1.player.Tile, chest.TileLocation) : 0;
            targets.Add(new Target(entry, chest, here, distance));
        }
        return targets;
    }

    /// <summary>Whether a bag item may be moved at all.</summary>
    private static bool CanGo(Item item, int slot, Farmer who, ModConfig config)
    {
        if (item is Tool || item.specialItem || item is SObject { questItem.Value: true } || !item.canBeTrashed())
            return false;
        if (slot == who.CurrentToolIndex)
            return false;   // what's in your hand stays
        return !(config.DepositKeepToolbar && slot < ToolbarRow);
    }

    /// <summary>How good a chest is for an item, or null if it doesn't hold it.</summary>
    private static Rank? RankFor(Target target, Item item, Farmer who, bool anyQuality)
    {
        bool sameKind = false;
        int amount = 0;
        foreach (Item? other in target.Chest.GetItemsForPlayer(who.UniqueMultiplayerID))
        {
            if (other == null || !SameThing(item, other))
                continue;
            bool stacks = other.canStackWith(item);
            if (!stacks && !anyQuality)
                continue;
            sameKind |= stacks;
            amount += other.Stack;
        }
        if (amount == 0)
            return null;
        return new Rank(sameKind, target.Entry.Favorite, target.Entry.Order, amount, target.Here, target.Distance);
    }

    /// <summary>The same item, ignoring quality. Names keep flavoured goods apart (each fruit's wine, each fish's roe).</summary>
    private static bool SameThing(Item a, Item b) =>
        a.GetType() == b.GetType()
        && a.QualifiedItemId == b.QualifiedItemId
        && a.Name == b.Name
        && (a is not ColoredObject colored || colored.color.Value == ((ColoredObject)b).color.Value);
}
