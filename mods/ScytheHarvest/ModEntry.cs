using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace ScytheHarvest;

/// <summary>
/// The game can already harvest any crop with a scythe, but only lets the Iridium Scythe do it. This lets every scythe.
/// Also: pick a crop while holding seeds and the held seed is planted in its place.
/// </summary>
public class ModEntry : Mod
{
    private static IMonitor log = null!;
    private static ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        log = this.Monitor;
        config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.GameLaunched += this.OnGameLaunched;
        try
        {
            var harmony = new Harmony(this.ModManifest.UniqueID);
            harmony.Patch(AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.performToolAction)),
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeToolAction)));
            harmony.Patch(AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.performUseAction)),
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeUseAction)));
            harmony.Patch(AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.performUseAction)),
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(RememberCrop)),
                postfix: new HarmonyMethod(typeof(ModEntry), nameof(PlantHeldSeed)));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Scythe Harvest couldn't start: " + ex, LogLevel.Error);
        }
    }

    private void OnGameLaunched(object? sender, GameLaunchedEventArgs e)
    {
        var gmcm = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
        if (gmcm == null)
            return;

        gmcm.Register(this.ModManifest, () => config = new ModConfig(), () => this.Helper.WriteConfig(config));
        gmcm.AddBoolOption(this.ModManifest, () => config.ScytheHarvest, v => config.ScytheHarvest = v,
            () => "Scythe harvests all crops", () => "The Iridium Scythe can always do this, as in the normal game.");
        gmcm.AddBoolOption(this.ModManifest, () => config.Replant, v => config.Replant = v,
            () => "Replant with held seeds", () => "Pick a crop while holding seeds to plant one there.");
    }

    /// <summary>A ripe crop which is normally picked by hand.</summary>
    private static bool IsRipeHandCrop(HoeDirt dirt) =>
        dirt.crop != null && (int)dirt.crop.GetHarvestMethod() == 0 && dirt.readyForHarvest();

    private static void RememberCrop(HoeDirt __instance, out bool __state) =>
        __state = __instance.crop != null && __instance.readyForHarvest();

    /// <summary>If that tap picked the crop and seeds are in hand, plant one there.</summary>
    private static void PlantHeldSeed(HoeDirt __instance, Vector2 tileLocation, bool __state)
    {
        try
        {
            // regrowing crops are still there, and so is anything which couldn't be picked
            if (!config.Replant || !__state || __instance.crop != null)
                return;

            Farmer who = Game1.player;
            if (who.ActiveObject is not { Category: StardewValley.Object.SeedsCategory } seed)
                return;

            // ground soil only: garden pots have their own planting rules
            if (__instance.Location?.terrainFeatures.TryGetValue(tileLocation, out TerrainFeature? here) != true || here != __instance)
                return;

            // the game's own checks and planting, so season, location and fertiliser rules apply
            if (__instance.canPlantThisSeedHere(seed.ItemId, false) && __instance.plant(seed.ItemId, who, false))
                who.reduceActiveItemByOne();
        }
        catch (Exception ex)
        {
            log.LogOnce("Couldn't plant the held seed: " + ex, LogLevel.Warn);
        }
    }

    /// <summary>A swing reaches a tile of soil.</summary>
    private static void BeforeToolAction(HoeDirt __instance, Tool t, Vector2 tileLocation)
    {
        try
        {
            if (!config.ScytheHarvest || t is not MeleeWeapon scythe || !scythe.isScythe() || !IsRipeHandCrop(__instance))
                return;

            // the last argument is the game's own "harvest this with a scythe"; true means the plant is used up
            if (__instance.crop.harvest((int)tileLocation.X, (int)tileLocation.Y, __instance, null, true))
                __instance.destroyCrop(true);
        }
        catch (Exception ex)
        {
            log.LogOnce("Couldn't harvest with the scythe: " + ex, LogLevel.Warn);
        }
    }

    /// <summary>Tapping a ripe crop while holding a scythe swings it, instead of picking just that one.</summary>
    private static bool BeforeUseAction(HoeDirt __instance, ref bool __result)
    {
        try
        {
            Farmer who = Game1.player;
            if (!config.ScytheHarvest || who.CurrentTool is not MeleeWeapon scythe || !scythe.isScythe() || !IsRipeHandCrop(__instance))
                return true;

            // the same steps the game takes for crops which need a scythe
            who.CanMove = false;
            who.UsingTool = true;
            who.canReleaseTool = true;
            who.Halt();
            try
            {
                scythe.beginUsing(Game1.currentLocation, (int)who.lastClick.X, (int)who.lastClick.Y, who);
            }
            catch (Exception)
            {
                // the game ignores errors here too
            }
            scythe.setFarmerAnimating(who);

            __result = true;
            return false;
        }
        catch (Exception ex)
        {
            log.LogOnce("Couldn't swing the scythe: " + ex, LogLevel.Warn);
            return true;
        }
    }
}
