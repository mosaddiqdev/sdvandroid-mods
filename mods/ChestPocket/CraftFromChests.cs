using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.Menus;
using StardewValley.Objects;

namespace ChestPocket;

/// <summary>
/// Let the crafting and cooking screens use items from chests. The game's own screens already take a list of extra
/// containers (that is how the kitchen uses the fridge), so this only adds more to that list. The game then counts
/// them, shows them in the recipe and takes them when you craft.
/// </summary>
internal static class CraftFromChests
{
    private static readonly System.Reflection.FieldInfo? Field = AccessTools.Field(typeof(CraftingPage), "_materialContainers");

    public static void OnMenuChanged(IClickableMenu? menu, ModConfig config, IMonitor monitor)
    {
        if (!config.CraftFromChests || menu == null)
            return;

        try
        {
            if (menu is CraftingPage standalone)
                Add(standalone, config, monitor);
            else if (menu is GameMenu game)
            {
                foreach (CraftingPage page in game.pages.OfType<CraftingPage>())
                    Add(page, config, monitor);
            }
        }
        catch (Exception ex)
        {
            monitor.Log("Craft from chests could not start, so crafting uses only the bag: " + ex, LogLevel.Warn);
        }
    }

    private static void Add(CraftingPage page, ModConfig config, IMonitor monitor)
    {
        if (Field == null || Field.FieldType != typeof(List<IInventory>))
        {
            monitor.Log("Craft from chests does not fit this game version, so crafting uses only the bag.", LogLevel.Warn);
            return;
        }

        // keep what the game already added (the fridge in a kitchen)
        var containers = new List<IInventory>(Field.GetValue(page) as List<IInventory> ?? new List<IInventory>());
        bool everywhere = config.CraftReach == Deposit.ReachEverywhere;
        GameLocation here = Game1.currentLocation;
        int added = 0;

        foreach (ChestEntry entry in ChestIndex.Find())
        {
            if (entry.Storage is not Chest chest || entry.Hidden || entry.InUse())
                continue;
            if (!everywhere && entry.Location != here && chest.SpecialChestType != Chest.SpecialChestTypes.JunimoChest)
                continue;

            IInventory items = chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID);
            // never list the same inventory twice, or its items would count twice (every Junimo chest shares one)
            if (containers.Any(p => ReferenceEquals(p, items) || ReferenceEquals(p, chest.Items)))
                continue;
            containers.Add(items);
            added++;
        }

        Field.SetValue(page, containers);
        monitor.Log($"Craft from chests: {added} chests added to the crafting screen ({config.CraftReach}).");
    }
}
