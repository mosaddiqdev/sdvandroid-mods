using System;
using System.Linq;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;

namespace BuilderView;

/// <summary>
/// The few places where the game is asked something this mod wants to answer differently, for the look only.
/// Each one answers like the game unless the player has switched a look on.
/// </summary>
internal static class Patches
{
    public static void Apply(Harmony harmony, IMonitor monitor)
    {
        void Try(string what, Action patch)
        {
            try
            {
                patch();
            }
            catch (Exception ex)
            {
                monitor.Log($"Couldn't set up {what}: {ex.Message}", LogLevel.Warn);
            }
        }

        HarmonyMethod Post(string name) => new(typeof(Patches), name);

        Try("the season look", () =>
        {
            harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.GetSeason), Type.EmptyTypes), postfix: Post(nameof(SeasonHere)));
            harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.GetSeasonForLocation), new[] { typeof(GameLocation) }), postfix: Post(nameof(SeasonFor)));
        });

        Try("the day and night look", () =>
        {
            harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.isDarkOut), new[] { typeof(GameLocation) }), postfix: Post(nameof(Dark)));
            harmony.Patch(AccessTools.Method(typeof(Game1), nameof(Game1.isStartingToGetDarkOut), new[] { typeof(GameLocation) }), postfix: Post(nameof(Dark)));
        });

        Try("the weather look", () =>
        {
            harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.IsRainingHere), Type.EmptyTypes), postfix: Post(nameof(RainHere)));
            harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.IsSnowingHere), Type.EmptyTypes), postfix: Post(nameof(SnowHere)));
            harmony.Patch(AccessTools.Method(typeof(GameLocation), nameof(GameLocation.IsLightningHere), Type.EmptyTypes), postfix: Post(nameof(LightningHere)));
        });

        Try("more zoom", () =>
        {
            Type? pinch = typeof(Game1).Assembly.GetTypes().FirstOrDefault(t => t.Name == "PinchZoom");
            if (pinch == null)
                throw new InvalidOperationException("this game has no pinch zoom");
            harmony.Patch(AccessTools.PropertyGetter(pinch, "MinZoom"), postfix: Post(nameof(MinZoom)));
        });

        Try("keeping animals inside", () =>
            harmony.Patch(AccessTools.Method(typeof(FarmAnimal), nameof(FarmAnimal.updateWhenNotCurrentLocation)), prefix: new HarmonyMethod(typeof(Patches), nameof(KeepInside))));
    }

    private static bool Here(GameLocation? place) => place != null && place == Game1.currentLocation && place.IsOutdoors;

    public static void SeasonHere(GameLocation __instance, ref Season __result)
    {
        if (Look.Season != SeasonLook.Auto && Here(__instance))
            __result = Chosen();
    }

    public static void SeasonFor(GameLocation? __0, ref Season __result)
    {
        if (Look.Season != SeasonLook.Auto && Here(__0))
            __result = Chosen();
    }

    public static Season Chosen() => Look.Season switch
    {
        SeasonLook.Spring => Season.Spring,
        SeasonLook.Summer => Season.Summer,
        SeasonLook.Fall => Season.Fall,
        _ => Season.Winter
    };

    /// <summary>Lamps and windows switch on by asking whether it is dark; the look answers for the place you are in.</summary>
    public static void Dark(GameLocation? __0, ref bool __result)
    {
        if (Look.Time != TimeLook.Auto && (__0 == null || __0 == Game1.currentLocation))
            __result = Look.Time == TimeLook.Night;
    }

    public static void RainHere(GameLocation __instance, ref bool __result)
    {
        if (Look.Weather != WeatherLook.Auto && Here(__instance))
            __result = Look.Weather == WeatherLook.Rain;
    }

    public static void SnowHere(GameLocation __instance, ref bool __result)
    {
        if (Look.Weather != WeatherLook.Auto && Here(__instance))
            __result = Look.Weather == WeatherLook.Snow;
    }

    public static void LightningHere(GameLocation __instance, ref bool __result)
    {
        if (Look.Weather is WeatherLook.Sun or WeatherLook.Snow && Here(__instance))
            __result = false;
    }

    public static void MinZoom(ref float __result)
    {
        if (Look.MinZoom != null)
            __result = Math.Min(__result, ZoomLimit.Floor);
    }

    /// <summary>The check which lets an animal walk out of its building runs here; skip it while they should stay in.</summary>
    public static bool KeepInside(Building? __0) => !(Look.KeepAnimalsInside && __0 != null);
}
