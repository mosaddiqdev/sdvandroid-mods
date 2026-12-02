using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace ChestPocket;

/// <summary>Pick a crop by hand while holding seeds, and one held seed is planted in its place.</summary>
internal static class Replant
{
    private static IMonitor log = null!;
    private static Func<bool> enabled = () => false;

    public static void Start(string id, IMonitor monitor, Func<bool> isOn)
    {
        log = monitor;
        enabled = isOn;
        try
        {
            var harmony = new Harmony(id + ".replant");
            harmony.Patch(AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.performUseAction)),
                prefix: new HarmonyMethod(typeof(Replant), nameof(Remember)),
                postfix: new HarmonyMethod(typeof(Replant), nameof(PlantHeldSeed)));
        }
        catch (Exception ex)
        {
            monitor.Log("Replant couldn't start: " + ex, LogLevel.Error);
        }
    }

    private static void Remember(HoeDirt __instance, out bool __state) =>
        __state = __instance.crop != null && __instance.readyForHarvest();

    private static void PlantHeldSeed(HoeDirt __instance, Vector2 tileLocation, bool __state)
    {
        try
        {
            // regrowing crops are still there, and so is anything which couldn't be picked
            if (!enabled() || !__state || __instance.crop != null)
                return;

            Farmer who = Game1.player;
            if (who.ActiveObject is not { Category: StardewValley.Object.SeedsCategory } seed)
                return;

            // ground soil only: garden pots have their own planting rules
            if (__instance.Location?.terrainFeatures.TryGetValue(tileLocation, out TerrainFeature? here) != true || here != __instance)
                return;

            // the game's own checks, so season, location and fertiliser rules apply
            if (__instance.canPlantThisSeedHere(seed.ItemId, false) && __instance.plant(seed.ItemId, who, false))
                who.reduceActiveItemByOne();
        }
        catch (Exception ex)
        {
            log.LogOnce("Couldn't plant the held seed: " + ex, LogLevel.Warn);
        }
    }
}
