using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace AllSeasonSeeds;

public class ModEntry : Mod
{
    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        OtherSeasons.Start(this.ModManifest.UniqueID, this.Monitor, () => this.config);
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () => this.Helper.WriteConfig(this.config));
        gmcm.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v,
            () => "Other seasons' stock", () => "Pierre also sells the other seasons' seeds and saplings on the days you are allowed.");
        gmcm.AddNumberOption(this.ModManifest, () => this.config.DaysPerSeason, v => this.config.DaysPerSeason = v,
            () => "Days per season", () => "How many days each season you can buy other seasons' stock. The first day you buy something uses one; you can buy as much as you like that day. Any day you choose.",
            min: 1, max: 28, interval: 1);
        gmcm.AddBoolOption(this.ModManifest, () => this.config.ShowMessage, v => this.config.ShowMessage = v,
            () => "Show a message", () => "A message on screen when Pierre's shop opens, saying what is on offer or that this season's chance is used up.");
    }
}
