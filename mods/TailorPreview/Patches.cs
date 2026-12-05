using System;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace TailorPreview;

/// <summary>Makes the sewing machine give the one you picked, when its recipe could have made it.</summary>
internal static class Patches
{
    /// <summary>The item you picked in the preview, while the sewing machine is open.</summary>
    public static string? Chosen;
    public static bool Enabled = true;

    public static void Apply(string id, IMonitor monitor)
    {
        var harmony = new Harmony(id);
        try
        {
            harmony.Patch(AccessTools.Method(typeof(TailoringMenu), "CraftItem"),
                postfix: new HarmonyMethod(typeof(Patches), nameof(AfterCraft)));
            harmony.Patch(AccessTools.Method(typeof(TailoringMenu), "IsMultipleResultCraft"),
                postfix: new HarmonyMethod(typeof(Patches), nameof(AfterMultiple)));
        }
        catch (Exception ex)
        {
            monitor.Log("Choosing the result is off, the sewing machine hook failed: " + ex.Message, LogLevel.Warn);
        }
    }

    private static bool Picked(object[] args, out string id)
    {
        id = Chosen ?? "";
        if (!Enabled || Chosen == null || args.Length < 2 || args[0] is not Item left || args[1] is not Item right)
            return false;
        var recipe = Catalog.Match(left, right);
        return recipe != null && Catalog.Pool(recipe).Contains(Chosen);
    }

    private static void AfterCraft(object[] __args, ref Item __result)
    {
        if (__result == null || !Picked(__args, out string id) || __result.QualifiedItemId == id)
            return;
        try
        {
            Item item = ItemRegistry.Create(id);
            if (item is Clothing wanted && __result is Clothing made)
                wanted.clothesColor.Value = made.clothesColor.Value;   // keep the dye the game worked out
            __result = item;
        }
        catch (Exception)
        {
            // leave what the game made
        }
    }

    /// <summary>The machine shows a question mark for random results; with a choice made it isn't random.</summary>
    private static void AfterMultiple(object[] __args, ref bool __result)
    {
        if (__result && Picked(__args, out _))
            __result = false;
    }
}
