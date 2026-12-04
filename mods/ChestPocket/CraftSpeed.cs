using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>
/// Two fixes for the crafting screen once chests are added to it.
/// 1. Lag: for every recipe, on every frame, the game copies every item of every chest into a new list and counts it.
///    With many chests that is thousands of items times dozens of recipes, sixty times a second. Here the list, and each
///    recipe's yes/no, are remembered for a fraction of a second (and forgotten at once after you craft).
/// 2. The amount slider: the game works out "how many can I make" from the bag only when you craft (not cook), so with
///    the ingredients in chests it never showed. Here it counts the chests too.
/// </summary>
internal static class CraftSpeed
{
    private const int KeepTicks = 20;

    private static IList<Item>? list;
    private static CraftingPage? owner;
    private static int builtAt;
    private static readonly Dictionary<string, bool> Can = new();

    public static void Apply(string id, IMonitor monitor)
    {
        var harmony = new Harmony(id + ".craftspeed");
        int done = 0;

        void Patch(string what, Action patch)
        {
            try
            {
                patch();
                done++;
            }
            catch (Exception ex)
            {
                monitor.Log($"Crafting fix '{what}' was skipped: {ex.Message}", LogLevel.Warn);
            }
        }

        var contents = AccessTools.Method(typeof(CraftingPage), "getContainerContents");
        Patch("remember the chest contents", () => harmony.Patch(contents,
            prefix: new HarmonyMethod(typeof(CraftSpeed), nameof(BeforeContents)),
            postfix: new HarmonyMethod(typeof(CraftSpeed), nameof(AfterContents))));
        Patch("remember what can be crafted", () => harmony.Patch(AccessTools.Method(typeof(CraftingRecipe), nameof(CraftingRecipe.doesFarmerHaveIngredientsInInventory)),
            prefix: new HarmonyMethod(typeof(CraftSpeed), nameof(BeforeHave)),
            postfix: new HarmonyMethod(typeof(CraftSpeed), nameof(AfterHave))));
        Patch("forget after crafting", () => harmony.Patch(AccessTools.Method(typeof(CraftingPage), "CraftSelectedRecipe"),
            prefix: new HarmonyMethod(typeof(CraftSpeed), nameof(Forget)),
            postfix: new HarmonyMethod(typeof(CraftSpeed), nameof(Forget))));
        foreach (string name in new[] { "SelectRecipe", "reset" })
        {
            Patch("amount slider (" + name + ")", () => harmony.Patch(AccessTools.Method(typeof(CraftingPage), name),
                postfix: new HarmonyMethod(typeof(CraftSpeed), nameof(FixSlider))));
        }
        monitor.Log($"Crafting fixes applied: {done} of 5.", done == 5 ? LogLevel.Info : LogLevel.Warn);
    }

    private static void Forget()
    {
        list = null;
        owner = null;
        Can.Clear();
    }

    private static bool BeforeContents(CraftingPage __instance, ref IList<Item> __result)
    {
        if (list != null && owner == __instance && Game1.ticks - builtAt >= 0 && Game1.ticks - builtAt < KeepTicks)
        {
            __result = list;
            return false;
        }
        return true;
    }

    private static void AfterContents(CraftingPage __instance, IList<Item>? __result)
    {
        if (__result == null || ReferenceEquals(__result, list))
            return;
        list = __result;
        owner = __instance;
        builtAt = Game1.ticks;
        Can.Clear();
    }

    private static bool BeforeHave(CraftingRecipe __instance, IList<Item>? extraToCheck, ref bool __result)
    {
        if (extraToCheck != null && ReferenceEquals(extraToCheck, list) && Can.TryGetValue(__instance.name, out bool known))
        {
            __result = known;
            return false;
        }
        return true;
    }

    private static void AfterHave(CraftingRecipe __instance, IList<Item>? extraToCheck, bool __result)
    {
        if (extraToCheck != null && ReferenceEquals(extraToCheck, list))
            Can[__instance.name] = __result;
    }

    /// <summary>Count the chests too when working out how many can be made, as the game does for cooking.</summary>
    private static void FixSlider(CraftingPage __instance)
    {
        try
        {
            var page = Traverse.Create(__instance);
            if (page.Field("cooking").GetValue<bool>() || !page.Field("showCraftButton").GetValue<bool>())
                return;
            var recipe = page.Field("hoverRecipe").GetValue<CraftingRecipe?>();
            var contents = AccessTools.Method(typeof(CraftingPage), "getContainerContents")?.Invoke(__instance, null) as IList<Item>;
            if (recipe == null || contents == null || contents.Count == 0)
                return;

            int stack = recipe.createItem().maximumStackSize();
            if (stack <= 1)
                return;

            int can = Math.Min(stack / Math.Max(1, recipe.numberProducedPerCraft), recipe.howManyCanWeMake(contents));
            if (can <= 1)
                return;
            page.Field("quantityWeCanMake").SetValue(can);
            page.Field("showQuantitySlider").SetValue(true);
            page.Field("quantityToCraft").SetValue(1);
            var button = page.Field("craftButton").GetValue<Rectangle>();
            button.Y = page.Field("craftYWithSlider").GetValue<int>();
            page.Field("craftButton").SetValue(button);
        }
        catch (Exception)
        {
            // the game's own choice stays
        }
    }
}
