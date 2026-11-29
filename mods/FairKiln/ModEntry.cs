using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Machines;

namespace FairKiln;

public class ModConfig
{
    public int WoodNeeded { get; set; } = 1;
    public int CoalMade { get; set; } = 1;
}

public class ModEntry : Mod
{
    private const string Asset = "Data/Machines";
    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!e.NameWithoutLocale.IsEquivalentTo(Asset))
            return;

        e.Edit(asset =>
        {
            if (!Kiln.Apply(asset.AsDictionary<string, MachineData>().Data, this.config.WoodNeeded, this.config.CoalMade))
                this.Monitor.Log("Couldn't find the charcoal kiln's wood rule, so nothing was changed.", LogLevel.Warn);
        });
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => this.config = new ModConfig(), () =>
        {
            this.Helper.WriteConfig(this.config);
            this.Helper.GameContent.InvalidateCache(Asset);   // reload with the new amounts
        });
        gmcm.AddNumberOption(this.ModManifest, () => this.config.WoodNeeded, v => this.config.WoodNeeded = v,
            () => "Wood needed", null, 1, 20);
        gmcm.AddNumberOption(this.ModManifest, () => this.config.CoalMade, v => this.config.CoalMade = v,
            () => "Coal made", () => "A kiln already running keeps its old amount.", 1, 20);
    }
}
