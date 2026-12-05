using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>
/// Locked bag slots. What sits in a locked slot stays there: "Organize" skips the slot, and neither the game's
/// "add to existing stacks" button nor Quick Stash moves anything out of it. Kept per save.
/// </summary>
internal static class Locks
{
    private const string Key = "locked-slots";
    private static readonly HashSet<int> Slots = new();

    /// <summary>True while the lock button is on: tapping a bag slot then locks or unlocks it.</summary>
    public static bool Mode;

    public static bool Any => Slots.Count > 0;
    public static bool IsLocked(int slot) => Slots.Contains(slot);

    public static void Toggle(IModHelper helper, int slot)
    {
        if (!Slots.Remove(slot))
            Slots.Add(slot);
        Save(helper);
    }

    public static void Load(IModHelper helper)
    {
        Slots.Clear();
        foreach (int slot in helper.Data.ReadSaveData<List<int>>(Key) ?? new List<int>())
            Slots.Add(slot);
    }

    public static void Clear()
    {
        Slots.Clear();
        Mode = false;
    }

    public static void Save(IModHelper helper)
    {
        if (Context.IsWorldReady)
            helper.Data.WriteSaveData(Key, Slots.OrderBy(s => s).ToList());
    }

    /// <summary>The bag's slots on the open screen, or null if this screen has none.</summary>
    public static InventoryMenu? Bag => Game1.activeClickableMenu switch
    {
        ItemGrabMenu grab => grab.inventory,
        GameMenu menu when menu.GetCurrentPage() is InventoryPage page => page.inventory,
        _ => null
    };

    /*********
    ** The game's own buttons
    *********/
    public static void Apply(string id, IMonitor monitor)
    {
        var harmony = new Harmony(id + ".locks");
        void Patch(string what, Action patch)
        {
            try
            {
                patch();
            }
            catch (Exception ex)
            {
                monitor.Log($"Slot locks: '{what}' was skipped: {ex.Message}", LogLevel.Warn);
            }
        }

        Patch("organize", () => harmony.Patch(AccessTools.Method(typeof(ItemGrabMenu), "organizeItemsInList"),
            prefix: new HarmonyMethod(typeof(Locks), nameof(BeforeOrganize))));
        Patch("add to stacks", () => harmony.Patch(AccessTools.Method(typeof(ItemGrabMenu), "FillOutStacks"),
            prefix: new HarmonyMethod(typeof(Locks), nameof(BeforeFill)),
            finalizer: new HarmonyMethod(typeof(Locks), nameof(AfterFill))));
    }

    /// <summary>Sort only the slots which are not locked, by handing the game's own sort a list of just those.</summary>
    private static bool BeforeOrganize(IList<Item> items)
    {
        if (!Any || !ReferenceEquals(items, Game1.player.Items))
            return true;

        try
        {
            var free = Enumerable.Range(0, items.Count).Where(i => !Slots.Contains(i)).ToList();
            var part = new List<Item>(free.Select(i => items[i]));
            AccessTools.Method(typeof(ItemGrabMenu), "organizeItemsInList").Invoke(null, new object[] { part });   // that list is not the bag, so this doesn't loop
            for (int k = 0; k < free.Count; k++)
                items[free[k]] = k < part.Count ? part[k] : null!;
            return false;
        }
        catch (Exception)
        {
            return true;   // on any surprise, do what the game does
        }
    }

    /// <summary>While "add to stacks" runs, locked slots look empty to it.</summary>
    private static void BeforeFill(out List<(int Slot, Item Item)> __state)
    {
        __state = new List<(int, Item)>();
        if (!Any)
            return;
        IList<Item> items = Game1.player.Items;
        foreach (int slot in Slots)
        {
            if (slot < items.Count && items[slot] != null)
            {
                __state.Add((slot, items[slot]));
                items[slot] = null!;
            }
        }
    }

    private static Exception? AfterFill(List<(int Slot, Item Item)> __state, Exception? __exception)
    {
        IList<Item> items = Game1.player.Items;
        foreach (var (slot, item) in __state)
        {
            if (items[slot] == null)
                items[slot] = item;
        }
        return __exception;   // pass any error on, as if nothing was here
    }

    /*********
    ** Drawing
    *********/
    public static string Look = "Padlock";   // Padlock, Border, Border and padlock, Dim and padlock

    public static void DrawSlots(SpriteBatch b)
    {
        InventoryMenu? bag = Bag;
        if (bag == null || (!Any && !Mode))
            return;

        for (int i = 0; i < bag.inventory.Count; i++)
        {
            bool locked = Slots.Contains(i);
            if (!locked && !Mode)
                continue;
            Rectangle slot = bag.inventory[i].bounds;
            int size = Math.Max(24, slot.Width / 3);
            var at = new Rectangle(slot.Right - size - 6, slot.Y + 6, size, size);
            if (locked)
            {
                if (Look == "Dim and padlock")
                    b.Draw(Game1.staminaRect, slot, Color.Black * 0.35f);
                if (Look is "Border" or "Border and padlock")
                {
                    Color edge = new(255, 214, 40);
                    int t = 4;
                    b.Draw(Game1.staminaRect, new Rectangle(slot.X, slot.Y, slot.Width, t), edge);
                    b.Draw(Game1.staminaRect, new Rectangle(slot.X, slot.Bottom - t, slot.Width, t), edge);
                    b.Draw(Game1.staminaRect, new Rectangle(slot.X, slot.Y, t, slot.Height), edge);
                    b.Draw(Game1.staminaRect, new Rectangle(slot.Right - t, slot.Y, t, slot.Height), edge);
                }
                if (Look != "Border")
                    Buttons.Padlock(b, at, 1f, closed: true);
            }
            else
                Buttons.Padlock(b, at, 0.35f, closed: false);   // in lock mode: where you can tap
        }
    }
}
