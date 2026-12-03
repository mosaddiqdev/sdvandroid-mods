using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.Internal;
using StardewValley.Menus;

namespace AllSeasonSeeds;

/// <summary>Adds the stock of the other seasons to Pierre's shop, on the days you are allowed.</summary>
internal static class OtherSeasons
{
    private const string Shop = "SeedShop";
    private const string UsedKey = "You.AllSeasonSeeds/Used";

    private static IMonitor log = null!;
    private static Func<ModConfig> config = () => new ModConfig();
    private static bool building;

    /// <summary>The items added today, so a purchase of one of them can be told apart from a normal one.</summary>
    private static readonly HashSet<string> Extras = new();

    public static void Start(string id, IMonitor monitor, Func<ModConfig> getConfig)
    {
        log = monitor;
        config = getConfig;
        try
        {
            var harmony = new Harmony(id);
            harmony.Patch(AccessTools.Method(typeof(ShopBuilder), nameof(ShopBuilder.GetShopStock), new[] { typeof(string), typeof(ShopData) }),
                postfix: new HarmonyMethod(typeof(OtherSeasons), nameof(AddStock)));
            harmony.Patch(AccessTools.Method(typeof(ShopMenu), "tryToPurchaseItem"),
                prefix: new HarmonyMethod(typeof(OtherSeasons), nameof(BeforePurchase)),
                postfix: new HarmonyMethod(typeof(OtherSeasons), nameof(AfterPurchase)));
        }
        catch (Exception ex)
        {
            monitor.Log("All Season Seeds couldn't start: " + ex, LogLevel.Error);
        }
    }

    /*********
    ** The days which are used up
    *********/
    private static string Tag => $"{Game1.year}/{Game1.currentSeason}";

    private static List<int> UsedDays()
    {
        if (Game1.player == null || !Game1.player.modData.TryGetValue(UsedKey, out string? text) || string.IsNullOrEmpty(text))
            return new List<int>();
        string[] parts = text.Split(':');
        if (parts.Length != 2 || parts[0] != Tag)   // a note from another season
            return new List<int>();
        return parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(d => int.TryParse(d, out int n) ? n : -1).Where(n => n > 0).ToList();
    }

    private static void MarkUsed()
    {
        var days = UsedDays();
        if (days.Contains(Game1.dayOfMonth))
            return;
        days.Add(Game1.dayOfMonth);
        Game1.player.modData[UsedKey] = Tag + ":" + string.Join(",", days);
    }

    /*********
    ** The shop
    *********/
    private static void AddStock(string shopId, ShopData shop, Dictionary<ISalable, ItemStockInformation> __result)
    {
        if (building || shopId != Shop || __result == null)
            return;

        Extras.Clear();
        ModConfig cfg = config();
        if (!cfg.Enabled || !Context.IsWorldReady)
            return;

        var days = UsedDays();
        if (!days.Contains(Game1.dayOfMonth) && days.Count >= Math.Max(1, cfg.DaysPerSeason))
        {
            if (cfg.ShowMessage)
                Game1.addHUDMessage(new HUDMessage($"Other seasons' stock: used up this season (day {string.Join(", ", days)})"));
            return;
        }

        building = true;
        Season real = Game1.season;
        try
        {
            var have = new HashSet<string>(__result.Keys.Select(item => item.QualifiedItemId));
            foreach (Season season in Enum.GetValues<Season>())
            {
                if (season == real)
                    continue;
                // the game's own stock for that season, with its own prices and rules
                Game1.season = season;
                foreach (var pair in ShopBuilder.GetShopStock(shopId, shop))
                {
                    if (have.Add(pair.Key.QualifiedItemId))
                    {
                        __result[pair.Key] = pair.Value;
                        Extras.Add(pair.Key.QualifiedItemId);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            log.Log("Couldn't add the other seasons' stock: " + ex, LogLevel.Error);
        }
        finally
        {
            Game1.season = real;
            building = false;
        }

        if (cfg.ShowMessage && Extras.Count > 0)
            Game1.addHUDMessage(new HUDMessage(days.Contains(Game1.dayOfMonth)
                ? "Other seasons' stock is in Pierre's shop today"
                : "Other seasons' stock is in Pierre's shop. Buying any uses up today"));
    }

    private static void BeforePurchase(ISalable item, out string __state) =>
        __state = (item?.QualifiedItemId ?? "") + "|" + (Game1.player?.Money ?? 0);

    private static void AfterPurchase(string __state)
    {
        try
        {
            string[] parts = __state.Split('|');
            if (parts.Length == 2 && Extras.Contains(parts[0]) && int.TryParse(parts[1], out int before) && Game1.player.Money < before)
                MarkUsed();   // money went down: it was bought
        }
        catch (Exception ex)
        {
            log.LogOnce("Couldn't note the purchase: " + ex.Message, LogLevel.Warn);
        }
    }
}
