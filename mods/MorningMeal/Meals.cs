using System;
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace MorningMeal;

/// <summary>Moves the chosen foods from the fridge into the bag.</summary>
internal static class Meals
{
    /// <summary>The fridge in the player's own house, and the mini-fridges standing in it (the same ones the kitchen uses).</summary>
    public static List<Chest> Fridges(Farmer player, bool miniFridges)
    {
        var found = new List<Chest>();
        GameLocation? home = Utility.getHomeOfFarmer(player);
        if (home == null)
            return found;

        Chest? main = home.GetFridge(true);   // null until the house has a kitchen
        if (main != null)
            found.Add(main);
        if (miniFridges)
        {
            foreach (SObject obj in home.objects.Values)
            {
                if (obj.bigCraftable.Value && obj is Chest chest && chest.fridge.Value && !found.Contains(chest))
                    found.Add(chest);
            }
        }
        return found;
    }

    public static void Run(ModConfig config, IMonitor log)
    {
        List<MealSlot> slots = config.Meals.Where(s => s.ItemId.Length > 0).ToList();
        if (!config.Enabled || slots.Count == 0)
            return;

        Farmer player = Game1.player;
        List<Chest> fridges = Fridges(player, config.UseMiniFridges);
        if (fridges.Count == 0)
        {
            log.Log("No fridge to take food from yet.");
            if (config.ShowMessages)
                Game1.showRedMessage("Morning Meal: your house has no fridge yet.");
            return;
        }

        foreach (MealSlot slot in slots)
            Take(slot, fridges, player, config, log);
    }

    private static void Take(MealSlot slot, List<Chest> fridges, Farmer player, ModConfig config, IMonitor log)
    {
        var data = ItemRegistry.GetData(slot.ItemId);
        if (data == null || data.IsErrorItem)
        {
            log.Log($"Skipped {slot.ItemId}: the game doesn't have this item (a removed mod?).", LogLevel.Warn);
            return;
        }

        int wanted = Math.Clamp(slot.Amount, 1, 99), got = 0;
        bool bagFull = false, busy = false;

        // every matching stack in the fridges, in the order of the quality rule
        var stacks = new List<(Chest Chest, Item Item)>();
        foreach (Chest chest in fridges)
        {
            // another player has it open: leave it alone
            if (Context.IsMultiplayer && chest.GetMutex().IsLocked())
            {
                busy = true;
                continue;
            }
            foreach (Item? item in chest.Items)
            {
                if (item != null && item.QualifiedItemId == slot.ItemId && Qualities.Accepts(slot.Quality, item.Quality))
                    stacks.Add((chest, item));
            }
        }
        stacks = (slot.Quality == Qualities.AnyBest
            ? stacks.OrderByDescending(s => s.Item.Quality)
            : stacks.OrderBy(s => s.Item.Quality)).ToList();

        foreach (var (chest, stack) in stacks)
        {
            if (got >= wanted)
                break;

            int count = Math.Min(stack.Stack, wanted - got);
            Item portion = stack.getOne();
            portion.Stack = count;

            // into the bag first, and only what went in leaves the fridge, so nothing can be lost
            Item? leftover = player.addItemToInventory(portion);
            int moved = count - (leftover?.Stack ?? 0);
            if (moved > 0)
            {
                stack.Stack -= moved;
                if (stack.Stack <= 0)
                {
                    int index = chest.Items.IndexOf(stack);
                    if (index >= 0)
                        chest.Items[index] = null;
                    chest.clearNulls();
                }
                got += moved;
            }
            if (leftover != null)
            {
                bagFull = true;
                break;
            }
        }

        string name = data.DisplayName;
        string which = Qualities.Number(slot.Quality) >= 0 ? $"{slot.Quality.ToLowerInvariant()}-quality " : "";
        log.Log($"{name} ({Qualities.Describe(slot.Quality)}): wanted {wanted}, took {got}{(bagFull ? ", bag full" : "")}{(busy ? ", a fridge was busy" : "")}.");
        if (!config.ShowMessages)
            return;

        if (got == wanted)
        {
            Game1.addHUDMessage(new HUDMessage($"Took {got} {name} from the fridge.") { messageSubject = ItemRegistry.Create(slot.ItemId, got) });
        }
        else if (bagFull)
        {
            string text = got > 0 ? $"Your bag is full. Took {got} of {wanted} {name}." : $"Your bag is full, so no {name} was taken.";
            Game1.showRedMessage(text);
        }
        else if (got > 0)
        {
            Game1.addHUDMessage(new HUDMessage($"Took {got} of {wanted} {name}. That's all the fridge had.") { messageSubject = ItemRegistry.Create(slot.ItemId, got) });
        }
        else
        {
            Game1.showRedMessage(busy ? $"The fridge is in use, so no {name} was taken." : $"No {which}{name} in the fridge.");
        }
    }
}
