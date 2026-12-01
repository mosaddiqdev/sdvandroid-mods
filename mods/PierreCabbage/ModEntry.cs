using System;
using System.Collections.Generic;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley.GameData.Shops;

namespace PierreCabbage;

public class ModConfig
{
    public bool Enabled { get; set; } = true;
    public int CabbagePrice { get; set; } = 1000;
}

/// <summary>Adds Red Cabbage and Red Cabbage Seeds to the top of Pierre's shop.</summary>
public class ModEntry : Mod
{
    private const int SeedPrice = 100;   // what Pierre asks from year 2

    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
    }

    private static bool IsShops(IAssetName name) =>
        name.Name.Replace('\\', '/').Equals("Data/Shops", StringComparison.OrdinalIgnoreCase);

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (!this.config.Enabled || !IsShops(e.NameWithoutLocale))
            return;

        e.Edit(asset =>
        {
            IDictionary<string, ShopData> shops = asset.AsDictionary<string, ShopData>().Data;
            if (!shops.TryGetValue("SeedShop", out ShopData? pierre))
            {
                this.Monitor.Log("Couldn't find Pierre's shop, so nothing was added.", LogLevel.Warn);
                return;
            }

            // IgnoreShopPriceModifiers: charge exactly these prices
            pierre.Items.Insert(0, new ShopItemData
            {
                Id = "You.PierreCabbage_Crop",
                ItemId = "(O)266",
                Price = Math.Max(0, this.config.CabbagePrice),
                IgnoreShopPriceModifiers = true
            });
            pierre.Items.Insert(1, new ShopItemData
            {
                Id = "You.PierreCabbage_Seeds",
                ItemId = "(O)485",
                Price = SeedPrice,
                IgnoreShopPriceModifiers = true,
                // not in the summers from year 2, when Pierre already sells them
                Condition = "ANY \"!SEASON summer\" \"!YEAR 2\""
            });
        });
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var menu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (menu == null)
            return;

        menu.Register(this.ModManifest, () => this.config = new ModConfig(), () =>
        {
            this.Helper.WriteConfig(this.config);
            this.Helper.GameContent.InvalidateCache(asset => IsShops(asset.NameWithoutLocale));
        });
        menu.AddBoolOption(this.ModManifest, () => this.config.Enabled, v => this.config.Enabled = v,
            () => "Sell Red Cabbage", () => "Pierre stocks the cabbage and its seeds all year.");
        menu.AddNumberOption(this.ModManifest, () => this.config.CabbagePrice, v => this.config.CabbagePrice = v,
            () => "Cabbage price", () => "Price of one Red Cabbage. Seeds are always 100g.", 100, 3000, 50);
    }
}
