using System;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace ChestPocket;

/// <summary>The game hides its toolbar while any menu is open. Keep it on screen while arranging buttons around it.</summary>
internal static class ToolbarInEditor
{
    public static void Apply(string id, IMonitor monitor)
    {
        try
        {
            new Harmony(id).Patch(AccessTools.PropertyGetter(typeof(Toolbar), "visible"),
                postfix: new HarmonyMethod(typeof(ToolbarInEditor), nameof(After)));
        }
        catch (Exception ex)
        {
            monitor.Log("The toolbar will be hidden in the layout editor: " + ex, LogLevel.Warn);
        }
    }

    private static void After(ref bool __result)
    {
        if (Game1.activeClickableMenu is LayoutMenu)
            __result = Game1.displayHUD;
    }
}
