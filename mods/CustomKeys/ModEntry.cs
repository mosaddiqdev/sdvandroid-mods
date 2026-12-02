using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace CustomKeys;

public class ModEntry : Mod
{
    private ModConfig config = new();
    private SButton? held;
    private bool heldSent;
    private KeyDef? heldKey;
    private bool keysHidden;

    /// <summary>Whether keys are shown on the current screen. By default that's only while playing, and never during scenes.</summary>
    private bool OnKeyScreen => !Scene.Busy && !Arranging && (Context.IsPlayerFree && Game1.activeClickableMenu == null
        || this.config.ShowKeysInMenus && Game1.activeClickableMenu is not (null or EditorMenu));

    /// <summary>Whether keys are drawn. Same rule as the game's toolbar, so they fade in and out with it; taps use <see cref="OnKeyScreen"/>.</summary>
    private bool DrawKeyScreen => Context.IsWorldReady && !Scene.HudHidden && !Arranging
        && (Game1.activeClickableMenu == null
            || this.config.ShowKeysInMenus && Game1.activeClickableMenu is not EditorMenu);

    /// <summary>Another mod is arranging its buttons: keys are shown so it can avoid them, but they don't respond.</summary>
    private static bool Arranging => Game1.activeClickableMenu?.GetType().FullName == "ChestPocket.LayoutMenu";

    /// <summary>The hide button only applies while it's enabled, so disabling it can't strand hidden keys.</summary>
    private bool KeysHidden => this.config.ShowHideButton && this.keysHidden;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();

        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
        helper.Events.GameLoop.UpdateTicking += this.OnUpdateTicking;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => this.held = null;
        helper.Events.Display.RenderedHud += (_, e) =>
        {
            if (Game1.activeClickableMenu == null)
                this.Draw(e.SpriteBatch);
        };
        helper.Events.Display.RenderedActiveMenu += (_, e) => this.Draw(e.SpriteBatch);
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        // optional: only if Generic Mod Config Menu is installed
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu == null)
            return;

        menu.Register(this.ModManifest,
            reset: () =>
            {
                this.config.ShowEditButton = true;
                this.config.ShowHideButton = true;
                this.config.SnapToGrid = false;
                this.config.ShowKeysInMenus = false;
            },
            save: () => this.Helper.WriteConfig(this.config));
        menu.AddBoolOption(this.ModManifest,
            getValue: () => this.config.ShowEditButton,
            setValue: value => this.config.ShowEditButton = value,
            name: () => "Show keyboard button",
            tooltip: () => "The button which opens the key editor. Your keys stay visible either way.");
        menu.AddBoolOption(this.ModManifest,
            getValue: () => this.config.ShowHideButton,
            setValue: value => this.config.ShowHideButton = value,
            name: () => "Show hide-keys button",
            tooltip: () => "An eye button which hides or shows all your keys.");
        menu.AddBoolOption(this.ModManifest,
            getValue: () => this.config.SnapToGrid,
            setValue: value => this.config.SnapToGrid = value,
            name: () => "Snap to grid",
            tooltip: () => "Line buttons up while dragging them in the editor.");
        menu.AddBoolOption(this.ModManifest,
            getValue: () => this.config.ShowKeysInMenus,
            setValue: value => this.config.ShowKeysInMenus = value,
            name: () => "Show keys in menus",
            tooltip: () => "Also show keys over menus, e.g. for Y/N boxes or looking up inventory items.");
    }

    private void Draw(SpriteBatch b)
    {
        bool arranging = Arranging;
        if (!this.DrawKeyScreen && !(arranging && Context.IsWorldReady && !Scene.HudHidden))
            return;

        if (!this.KeysHidden)
        {
            foreach (KeyDef k in this.config.Keys.Where(k => !k.Hidden))
                Ui.Box(b, Ui.Bounds(k), k.Name, k.Opacity, k.Style, this.held != null && k == this.heldKey);
        }

        if (this.config.ShowHideButton)
            Ui.HideButton(b, this.config.HideButton, this.keysHidden, this.config.HideButton.Opacity);

        if (this.config.ShowEditButton && (Game1.activeClickableMenu == null || arranging))
            Ui.KeyboardButton(b, this.config.EditButton, this.config.EditButton.Opacity);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != SButton.MouseLeft || !this.OnKeyScreen)
            return;

        // Buttons are drawn at UI scale, but this event doesn't run in UI mode, so
        // GetScaledScreenPixels() would leave the tap at zoom scale. Convert explicitly.
        Vector2 p = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        Point point = new((int)p.X, (int)p.Y);

        if (this.config.ShowEditButton && Context.IsPlayerFree && Ui.Bounds(this.config.EditButton).Contains(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("bigSelect");
            Game1.activeClickableMenu = new EditorMenu(this.config, () => this.Helper.WriteConfig(this.config));
            return;
        }

        if (this.config.ShowHideButton && Ui.Bounds(this.config.HideButton).Contains(point))
        {
            this.Helper.Input.Suppress(e.Button);
            Game1.playSound("smallSelect");
            this.keysHidden = !this.keysHidden;
            return;
        }

        if (this.KeysHidden)
            return;

        // last drawn is on top, so check in reverse
        for (int i = this.config.Keys.Count - 1; i >= 0; i--)
        {
            KeyDef k = this.config.Keys[i];
            if (k.Hidden || !Ui.Bounds(k).Contains(point))
                continue;

            // stop the tap from also moving the farmer or clicking the menu behind
            this.Helper.Input.Suppress(e.Button);

            if (Enum.TryParse(k.Key, true, out SButton button) && button != SButton.None && button != SButton.MouseLeft)
            {
                this.held = button;
                this.heldKey = k;
                Game1.playSound("smallSelect");
                this.heldSent = false;
            }
            else
                this.Monitor.Log($"'{k.Key}' isn't a usable key name.", LogLevel.Warn);
            return;
        }
    }

    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs e)
    {
        if (this.held is not SButton button)
            return;

        // SMAPI keeps a suppressed button flagged until the finger lifts.
        // The key is always sent at least once, so quick taps register.
        if (this.heldSent && !this.Helper.Input.IsSuppressed(SButton.MouseLeft))
        {
            this.held = null;
            return;
        }

        this.Press(button);
        this.heldSent = true;
    }

    /// <summary>Press a key for this tick. SMAPI has no public API for this, so call its input state directly.</summary>
    private void Press(SButton button)
    {
        object input = Game1.input;
        MethodInfo? method = input.GetType().GetMethod("OverrideButton",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, new[] { typeof(SButton), typeof(bool) }, null);

        if (method == null)
        {
            this.Monitor.LogOnce("This SMAPI version has no OverrideButton method, so keys can't be sent.", LogLevel.Error);
            return;
        }

        method.Invoke(input, new object[] { button, true });
    }
}
