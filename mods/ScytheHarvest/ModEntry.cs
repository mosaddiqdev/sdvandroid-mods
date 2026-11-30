using System;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace ScytheHarvest;

/// <summary>
/// The game can already harvest any crop with a scythe, but only lets the Iridium Scythe do it. This lets every scythe.
/// </summary>
public class ModEntry : Mod
{
    private static IMonitor log = null!;

    public override void Entry(IModHelper helper)
    {
        log = this.Monitor;
        try
        {
            var harmony = new Harmony(this.ModManifest.UniqueID);
            harmony.Patch(AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.performToolAction)),
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeToolAction)));
            harmony.Patch(AccessTools.Method(typeof(HoeDirt), nameof(HoeDirt.performUseAction)),
                prefix: new HarmonyMethod(typeof(ModEntry), nameof(BeforeUseAction)));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Scythe Harvest couldn't start: " + ex, LogLevel.Error);
        }
    }

    /// <summary>A ripe crop which is normally picked by hand.</summary>
    private static bool IsRipeHandCrop(HoeDirt dirt) =>
        dirt.crop != null && (int)dirt.crop.GetHarvestMethod() == 0 && dirt.readyForHarvest();

    /// <summary>A swing reaches a tile of soil.</summary>
    private static void BeforeToolAction(HoeDirt __instance, Tool t, Vector2 tileLocation)
    {
        try
        {
            if (t is not MeleeWeapon scythe || !scythe.isScythe() || !IsRipeHandCrop(__instance))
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
            if (who.CurrentTool is not MeleeWeapon scythe || !scythe.isScythe() || !IsRipeHandCrop(__instance))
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
