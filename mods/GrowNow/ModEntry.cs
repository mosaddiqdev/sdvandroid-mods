using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace GrowNow;

/// <summary>One key grows every crop everywhere to harvest size, using the game's own Crop.growCompletely.</summary>
public class ModEntry : Mod
{
    private ModConfig config = new();

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != this.config.GrowKey || !Context.IsPlayerFree)
            return;
        int grown = 0;
        Utility.ForEachLocation(loc =>
        {
            foreach (var pair in loc.terrainFeatures.Pairs)
                grown += GrowDirt(pair.Value as HoeDirt);
            foreach (var pair in loc.objects.Pairs)
                grown += GrowDirt(pair.Value is StardewValley.Objects.IndoorPot pot ? pot.hoeDirt.Value : null);
            return true;
        });
        Game1.addHUDMessage(new HUDMessage(grown == 0 ? "No crops to grow." : $"Grew {grown} crop{(grown == 1 ? "" : "s")}.") { noIcon = true });
    }

    private static int GrowDirt(HoeDirt? dirt)
    {
        Crop? crop = dirt?.crop;
        if (crop == null || crop.dead.Value || crop.fullyGrown.Value && crop.currentPhase.Value >= crop.phaseDays.Count - 1)
            return 0;
        if (crop.currentPhase.Value >= crop.phaseDays.Count - 1)
            return 0;
        crop.growCompletely();
        return 1;
    }
}
