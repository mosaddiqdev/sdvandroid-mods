using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Mobile;

namespace EasyTouch;

/// <summary>The parts on the screen while playing: menu pages, zoom and screenshot buttons, 12 slot toolbar, PC date box.</summary>
internal class Hud
{
    private record Button(string Label, Rectangle Area, Action Run);

    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly Func<ModConfig> config;

    private bool pagesOpen;
    private bool resized;                    // whether the toolbar slot size is ours
    private bool shoot;                      // take the screenshot on the next update, outside drawing
    private DayTimeMoneyBox? gameDateBox;    // the game's own, while ours stands in
    private bool dateBoxFailed;

    public Hud(IModHelper helper, IMonitor monitor, Func<ModConfig> config)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.config = config;
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
    }

    /// <summary>Back at the title screen: hand everything back to the game.</summary>
    public void Forget()
    {
        this.pagesOpen = false;
        this.shoot = false;
        this.RestoreToolbar();
    }

    private static bool Playing =>
        Context.IsWorldReady && Game1.activeClickableMenu == null && !Scene.Busy;

    private List<Button> Buttons()
    {
        ModConfig set = this.config();
        var wanted = new List<(string Label, Action Run)>();
        if (set.TabsButton)
            wanted.Add(("Menu", () => this.pagesOpen = !this.pagesOpen));
        if (set.ZoomButtons)
        {
            wanted.Add(("-", () => Zoom(closer: false)));
            wanted.Add(("+", () => Zoom(closer: true)));
        }
        if (set.ScreenshotButton)
            wanted.Add(("Photo", () => this.shoot = true));

        var buttons = new List<Button>();
        if (wanted.Count == 0)
            return buttons;

        Rectangle view = UiView.Rect;
        int size = Math.Clamp(set.HudButtonSize, 48, 96);
        int total = wanted.Count * (size + 6) - 6;

        // by default, a row to the left of the game's menu and journal buttons (drawn at the date box's scale)
        int right = view.Width - 96, top = 160;
        if (Game1.dayTimeMoneyBox is { buttonGameMenu: { } menu } box)
        {
            float scale = Game1.DateTimeScale;
            int y = menu.bounds.Y;
            if (box.questButton != null && Game1.player.hasVisibleQuests)
                y = Math.Min(y, box.questButton.bounds.Y);
            right = (int)(menu.bounds.X * scale) - 8;
            top = (int)(y * scale);
        }
        int x = set.HudX >= 0 ? view.Width * set.HudX / 100 : right - total;
        top = set.HudY >= 0 ? view.Height * set.HudY / 100 : top;

        Rectangle[] row = Logic.Row(view, wanted.Count, x + total / 2, top, width: size, height: size);
        for (int i = 0; i < row.Length; i++)
            buttons.Add(new Button(wanted[i].Label, row[i], wanted[i].Run));

        if (this.pagesOpen && set.TabsButton)
            this.AddPages(buttons, view, row[0].Bottom + 6);
        return buttons;
    }

    private void AddPages(List<Button> buttons, Rectangle view, int top)
    {
        (string Name, int Tab)[] pages =
        {
            ("Bag", GameMenu.inventoryTab), ("Skills", GameMenu.skillsTab), ("Social", GameMenu.socialTab),
            ("Map", GameMenu.mapTab), ("Crafting", GameMenu.craftingTab), ("Animals", GameMenu.animalsTab),
            ("Powers", GameMenu.powersTab), ("Collections", GameMenu.collectionsTab), ("Options", GameMenu.optionsTab)
        };

        const int width = 150, height = 60, gap = 4, columns = 3;
        int total = columns * width + (columns - 1) * gap;
        int rows = (pages.Length + columns - 1) / columns;
        int x = Math.Max(8, view.Width - total - 96);
        top = Math.Clamp(top, 8, Math.Max(8, view.Height - rows * (height + gap)));

        for (int i = 0; i < pages.Length; i++)
        {
            int tab = pages[i].Tab;
            var area = new Rectangle(x + i % columns * (width + gap), top + i / columns * (height + gap), width, height);
            buttons.Add(new Button(pages[i].Name, area, () =>
            {
                this.pagesOpen = false;
                Game1.activeClickableMenu = new GameMenu(tab);
            }));
        }
    }

    private static void Zoom(bool closer)
    {
        Rectangle screen = Game1.graphics.GraphicsDevice.Viewport.Bounds;
        float least = Math.Max(screen.Width, screen.Height) / 4096f;
        float zoom = Logic.Zoom(Game1.options.desiredBaseZoomLevel, closer, least);

        // what the game's own zoom_level command does, so pinch zoom carries on from here
        PinchZoom.Instance.SetZoomLevel(zoom);
        Game1.options.desiredBaseZoomLevel = zoom;
        Game1.game1.refreshWindowSettings();
    }

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!Playing)
            return;
        foreach (Button button in this.Buttons())
            Ui.Button(e.SpriteBatch, button.Area, button.Label);
    }

    // high priority, so a tap on our buttons doesn't also walk or use a tool
    [EventPriority(EventPriority.High)]
    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        // not mid-swing or mid-bite: opening a menu then can leave the farmer stuck
        if (e.Button != SButton.MouseLeft || !Playing || Game1.player.UsingTool || Game1.player.isEating)
            return;

        Vector2 p = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        Point tap = new((int)p.X, (int)p.Y);

        foreach (Button button in this.Buttons())
        {
            if (!button.Area.Contains(tap))
                continue;

            this.helper.Input.Suppress(e.Button);
            Game1.playSound("smallSelect");
            button.Run();
            return;
        }
        this.pagesOpen = false;   // a tap anywhere else closes the page list
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        if (Game1.activeClickableMenu != null)
            this.pagesOpen = false;
        this.UpdateToolbar();
        this.UpdateDateBox();

        if (this.shoot)
        {
            this.shoot = false;
            this.Screenshot();
        }
    }

    private void Screenshot()
    {
        try
        {
            string? name = Game1.game1.takeMapScreenshot(Math.Clamp(this.config().ScreenshotSize, 25, 100) / 100f, null, null);
            if (name == null)
            {
                Game1.addHUDMessage(new HUDMessage("Screenshot failed"));
                return;
            }
            Game1.playSound("cameraNoise");
            Game1.addHUDMessage(new HUDMessage("Saved " + name));
            this.monitor.Log($"Screenshot '{name}' saved in {Game1.game1.GetScreenshotFolder()}", LogLevel.Info);
        }
        catch (Exception ex)
        {
            Game1.addHUDMessage(new HUDMessage("Screenshot failed"));
            this.monitor.Log("Screenshot failed: " + ex, LogLevel.Error);
        }
    }

    /// <summary>The game shows as many slots as fit, so smaller slots mean more of them.</summary>
    private void UpdateToolbar()
    {
        if (!this.config().TwelveSlotToolbar)
        {
            this.RestoreToolbar();
            return;
        }

        Rectangle view = UiView.Rect;
        int length;
        if (Game1.options.verticalToolbar)
            length = view.Height;
        else
        {
            // the same room the game allows: beside the menu button, or beside the date box when at the top
            length = view.Width - 128 - Game1.toolbarPaddingX;
            if (Game1.dayTimeMoneyBox != null)
                length = Math.Min(length, (int)(Game1.dayTimeMoneyBox.position.X * Game1.DateTimeScale) - 12);
        }

        // the toolbar notices the change and lays itself out again
        Game1.maxItemSlotSize = Logic.ToolbarSlot(Game1.options.toolbarSlotSize, length);
        this.resized = true;
    }

    private void RestoreToolbar()
    {
        if (!this.resized)
            return;
        Game1.maxItemSlotSize = Game1.options.toolbarSlotSize;
        this.resized = false;
    }

    private void UpdateDateBox()
    {
        bool wanted = this.config().PcDateBox && !this.dateBoxFailed;
        DayTimeMoneyBox? now = Game1.dayTimeMoneyBox;
        if (now == null)
            return;

        if (wanted && now is not PcDateBox)
        {
            try
            {
                this.gameDateBox = now;
                Swap(now, new PcDateBox(now, this.OnDateBoxError));
            }
            catch (Exception ex)
            {
                this.OnDateBoxError(ex);
            }
        }
        else if (!wanted && now is PcDateBox && this.gameDateBox != null)
        {
            Swap(now, this.gameDateBox);
            this.gameDateBox = null;
        }
    }

    private static void Swap(DayTimeMoneyBox from, DayTimeMoneyBox to)
    {
        int at = Game1.onScreenMenus.IndexOf(from);
        if (at >= 0)
            Game1.onScreenMenus[at] = to;
        Game1.dayTimeMoneyBox = to;
    }

    private void OnDateBoxError(Exception ex)
    {
        if (this.dateBoxFailed)
            return;
        this.dateBoxFailed = true;   // the next update puts the game's own back
        this.monitor.Log("The PC style date box failed, so the game's own is back: " + ex, LogLevel.Error);
    }
}
