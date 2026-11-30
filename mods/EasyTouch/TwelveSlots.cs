using System;
using System.Reflection;
using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace EasyTouch;

/// <summary>
/// 12 items on the toolbar. The game works out how many to show from the screen size, so the answer is replaced with 12
/// (the way Touch UI Enhanced does it). Only the horizontal toolbar is made for this, so the vertical one is turned off.
/// </summary>
internal class TwelveSlots
{
    private static bool active;

    private readonly IMonitor monitor;
    private readonly Func<ModConfig> config;
    private readonly bool patched;
    private bool? wasVertical;

    public TwelveSlots(IModHelper helper, IMonitor monitor, string id, Func<ModConfig> config)
    {
        this.monitor = monitor;
        this.config = config;
        try
        {
            MethodInfo count = typeof(Toolbar).GetProperty("maxVisibleItems",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetGetMethod(nonPublic: true)
                ?? throw new MissingMethodException(nameof(Toolbar), "maxVisibleItems");
            new Harmony(id).Patch(count, postfix: new HarmonyMethod(typeof(TwelveSlots), nameof(AfterCount)));
            this.patched = true;
        }
        catch (Exception ex)
        {
            monitor.Log("The 12 slot toolbar isn't available: " + ex, LogLevel.Error);
            return;
        }
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
    }

    private static void AfterCount(ref int __result)
    {
        if (active && !Game1.options.verticalToolbar)
            __result = 12;
    }

    /// <summary>Back at the title screen.</summary>
    public void Forget()
    {
        active = false;
        this.wasVertical = null;   // the option belongs to the save being left
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!this.patched || !Context.IsWorldReady)
            return;

        if (!this.config().TwelveSlotToolbar)
        {
            this.Restore();
            return;
        }

        if (!active)
            this.monitor.Log($"12 slot toolbar on. Screen width {UiView.Rect.Width}, vertical toolbar was {Game1.options.verticalToolbar}.");
        active = true;
        if (Game1.options.verticalToolbar)
        {
            this.wasVertical ??= true;
            Game1.options.verticalToolbar = false;
        }

        // 12 must fit beside the menu button, or beside the date box when the toolbar moves to the top
        int length = UiView.Rect.Width - 128 - Game1.toolbarPaddingX;
        if (Game1.dayTimeMoneyBox != null)
            length = Math.Min(length, (int)(Game1.dayTimeMoneyBox.position.X * Game1.DateTimeScale) - 24 - Game1.toolbarPaddingX);

        // the toolbar notices the change and lays itself out again
        Game1.maxItemSlotSize = Logic.ToolbarSlot(Game1.options.toolbarSlotSize, length);
    }

    private void Restore()
    {
        if (!active)
            return;
        active = false;
        Game1.maxItemSlotSize = Game1.options.toolbarSlotSize;
        if (this.wasVertical == true)
            Game1.options.verticalToolbar = true;
        this.wasVertical = null;
    }
}
