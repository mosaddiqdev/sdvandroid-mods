using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buffs;

namespace TrinketSpeed;

/// <summary>While any trinket is equipped you get +1 speed, the same as a cup of coffee.</summary>
public class ModEntry : Mod
{
    private const string BuffId = "You.TrinketSpeed/Speed";

    public override void Entry(IModHelper helper)
    {
        helper.Events.GameLoop.UpdateTicked += this.OnUpdateTicked;
        // an endless buff is saved with the player, so take it off while saving; it comes straight back after
        helper.Events.GameLoop.Saving += (_, _) => this.Take();
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady || Game1.ticks % 20 != 0)
            return;

        bool worn = false;
        foreach (var trinket in Game1.player.trinketItems)
        {
            if (trinket != null)
                worn = true;
        }

        if (worn && !Game1.player.buffs.IsApplied(BuffId))
        {
            Game1.player.applyBuff(new Buff(
                id: BuffId,
                source: "Trinket",
                displaySource: "Trinket",
                duration: Buff.ENDLESS,
                iconTexture: Game1.buffsIcons,
                iconSheetIndex: 9,
                effects: new BuffEffects { Speed = { Value = 1f } },
                displayName: "Trinket Speed",
                description: "A trinket makes you a little faster."));
        }
        else if (!worn)
            this.Take();
    }

    private void Take()
    {
        if (Context.IsWorldReady && Game1.player.buffs.IsApplied(BuffId))
            Game1.player.buffs.Remove(BuffId);
    }
}
