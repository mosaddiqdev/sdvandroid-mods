using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace WalnutRecount;

/// <summary>Runs the game's own "/recountnuts" command, for phones where there is no chat box to type it in.</summary>
public class ModEntry : Mod
{
    private ModConfig config = new();
    private bool recountNow;   // the switch in the settings menu; never saved

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        helper.Events.GameLoop.DayStarted += (_, _) =>
        {
            if (this.config.RecountEachDay)
                this.Recount(quiet: true);
        };
        helper.Events.Input.ButtonPressed += (_, e) =>
        {
            if (Context.IsWorldReady && Game1.activeClickableMenu == null && e.Button == this.config.RecountKey && e.Button != SButton.None)
                this.Recount(quiet: false);
        };
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), this.OnSaved);
        gmcm.AddBoolOption(this.ModManifest, () => this.recountNow, v => this.recountNow = v,
            () => "Recount golden walnuts now",
            () => "Turn this on, then save and close the menu. The game recounts your golden walnuts and shows the answer on screen. It switches itself off again.");
        gmcm.AddBoolOption(this.ModManifest, () => this.config.RecountEachDay, v => this.config.RecountEachDay = v,
            () => "Recount every morning", () => "Recount at the start of every day. You only need this if the count keeps going wrong.");
        gmcm.AddKeybind(this.ModManifest, () => this.config.RecountKey, v => this.config.RecountKey = v,
            () => "Recount key", () => "A key which recounts. None = off. Custom Keys can press it for you.");
    }

    private void OnSaved()
    {
        this.Helper.WriteConfig(this.config);
        if (!this.recountNow)
            return;

        this.recountNow = false;
        if (!Context.IsWorldReady)
        {
            this.Monitor.Log("Load a save first, then try again.", LogLevel.Info);
            return;
        }
        this.Recount(quiet: false);
    }

    private void Recount(bool quiet)
    {
        try
        {
            if (!Game1.IsMasterGame)
            {
                if (!quiet)
                    Game1.addHUDMessage(new HUDMessage("Only the host can recount golden walnuts."));
                return;
            }

            int before = Game1.netWorldState.Value.GoldenWalnutsFound;
            Game1.game1.RecountWalnuts();   // the same code as the chat command
            int after = Game1.netWorldState.Value.GoldenWalnutsFound;

            this.Monitor.Log($"Golden walnuts found: {before} -> {after} of 130.", LogLevel.Info);
            if (!quiet || before != after)
                Game1.addHUDMessage(new HUDMessage(before == after
                    ? $"Golden walnuts found: {after} of 130 (no change)"
                    : $"Golden walnuts found: {before} -> {after} of 130"));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Couldn't recount: " + ex, LogLevel.Error);
            if (!quiet)
                Game1.addHUDMessage(new HUDMessage("Couldn't recount golden walnuts. See the SMAPI log."));
        }
    }
}
