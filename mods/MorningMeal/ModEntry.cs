using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace MorningMeal;

/// <summary>
/// Every morning, the foods you chose move from your fridge into your bag. You eat them when you want, so the food's
/// buff (which lasts only a few minutes, and is cleared when you sleep) starts when you need it.
/// </summary>
public class ModEntry : Mod
{
    /// <summary>Saved in the player's own save data, so loading an older save gives the food again.</summary>
    private const string LastDayKey = "You.MorningMeal/LastDay";

    private ModConfig config = new();
    private Rectangle pickArea;      // the "Choose foods" button inside Generic Mod Config Menu
    private int pickDrawnAt = -10;   // the last tick it was on screen

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        this.config.Tidy();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        if (!this.config.Enabled || this.config.Meals.All(m => m.ItemId.Length == 0))
            return;

        // this event also fires after loading a save, so remember which day was served
        string today = ((int)Game1.stats.DaysPlayed).ToString();
        if (Game1.player.modData.TryGetValue(LastDayKey, out string? served) && served == today)
            return;

        Meals.Run(this.config, this.Monitor);
        Game1.player.modData[LastDayKey] = today;
    }

    /*********
    ** Settings menu
    *********/
    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu == null)
            return;

        menu.Register(this.ModManifest, () => { this.config = new ModConfig(); this.config.Tidy(); }, () => this.Helper.WriteConfig(this.config));
        menu.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v, () => "Fetch food each morning",
            () => "Turn this off to stop, and keep your choices.");
        this.AddPickButton();
        menu.AddBoolOption(this.ModManifest, () => this.config.UseMiniFridges, v => this.config.UseMiniFridges = v, () => "Use mini-fridges too",
            () => "Also take food from mini-fridges standing in your house.");
        menu.AddBoolOption(this.ModManifest, () => this.config.ShowMessages, v => this.config.ShowMessages = v, () => "Show messages",
            () => "Tell you what was taken, or why nothing was.");
    }

    private void AddPickButton()
    {
        try
        {
            var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuDrawApi>("spacechase0.GenericModConfigMenu");
            if (menu == null)
            {
                this.Monitor.Log("This Generic Mod Config Menu can't show the \"Choose foods\" button.", LogLevel.Warn);
                return;
            }
            menu.AddComplexOption(this.ModManifest, () => "Foods", this.DrawPickOption,
                tooltip: () => "Choose up to 3 foods, with quality and amount.", height: () => 72);
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Couldn't add the \"Choose foods\" button: " + ex, LogLevel.Warn);
        }
    }

    /// <summary>Draw the button in Generic Mod Config Menu, with what is chosen beside it. Taps are handled in <see cref="OnButtonPressed"/>.</summary>
    private void DrawPickOption(Microsoft.Xna.Framework.Graphics.SpriteBatch b, Vector2 position)
    {
        const string label = "Choose foods";
        Vector2 size = Game1.smallFont.MeasureString(label);
        var area = new Rectangle((int)position.X, (int)position.Y, Math.Max(200, (int)size.X + 40), 60);
        Ui.GameBox(b, area);
        b.DrawString(Game1.smallFont, label, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2)), Game1.textColor);

        string summary = string.Join(", ", this.config.Meals
            .Where(m => m.ItemId.Length > 0)
            .Select(m => $"{ItemRegistry.GetData(m.ItemId)?.DisplayName ?? m.ItemId} x{m.Amount}"));
        if (summary.Length == 0)
            summary = "nothing chosen";
        b.DrawString(Game1.smallFont, summary, new Vector2(area.Right + 20, (int)(area.Center.Y - Game1.smallFont.MeasureString(summary).Y / 2)), Game1.textColor * 0.8f);

        this.pickArea = area;
        this.pickDrawnAt = Game1.ticks;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != SButton.MouseLeft || Game1.ticks - this.pickDrawnAt > 2)
            return;

        // the button is drawn at UI scale, so convert the tap to match
        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        if (!this.pickArea.Contains(new Point((int)at.X, (int)at.Y)))
            return;

        this.Helper.Input.Suppress(e.Button);
        this.pickDrawnAt = -10;
        Game1.playSound("bigSelect");
        Game1.activeClickableMenu = new MealMenu(this.config, () => this.Helper.WriteConfig(this.config),
            () => this.Helper.Input.IsDown(SButton.MouseLeft) || this.Helper.Input.IsSuppressed(SButton.MouseLeft), Game1.activeClickableMenu);
    }
}
