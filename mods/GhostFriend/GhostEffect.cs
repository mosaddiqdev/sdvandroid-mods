using System.Globalization;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buffs;
using StardewValley.Objects.Trinkets;

namespace GhostFriend;

/// <summary>What the Hooded Lantern does. The game builds this class from the trinket's data entry (TrinketEffectClass). Its level and
/// hood colour come from the trinket's random seed, the same way the game's own trinkets get theirs, so they survive saves and change
/// when the trinket is reforged at the anvil. While it sits in a trinket slot, Update runs every tick.</summary>
public class GhostEffect : TrinketEffect
{
    private const string BuffId = "You.GhostFriend_LightStep";

    public int Level = 1;
    public int Hue;

    public GhostEffect(Trinket trinket)
        : base(trinket)
    {
    }

    public override bool GenerateRandomStats(Trinket trinket)
    {
        var rng = Utility.CreateRandom(trinket.generationSeed.Value, 7771.0, 41.0, 5.0, 3.0);
        double r = rng.NextDouble();
        this.Level = r < 0.35 ? 1 : r < 0.65 ? 2 : r < 0.87 ? 3 : 4;
        this.Hue = rng.Next(3);

        trinket.ParentSheetIndex = this.Hue;   // the icon in the sheet has one picture per hood colour
        trinket.displayNameOverrideTemplate.Value = $"Hooded Lantern ({LanternStats.HueNames[this.Hue]})";
        trinket.descriptionSubstitutionTemplates.Clear();
        trinket.descriptionSubstitutionTemplates.Add(this.Level.ToString(CultureInfo.InvariantCulture));
        trinket.descriptionSubstitutionTemplates.Add(LanternStats.Speed(this.Level).ToString("0.##", CultureInfo.InvariantCulture));
        trinket.descriptionSubstitutionTemplates.Add(LanternStats.Tiles(this.Level).ToString(CultureInfo.InvariantCulture));
        trinket.descriptionSubstitutionTemplates.Add(LanternStats.Seconds(this.Level).ToString(CultureInfo.InvariantCulture));
        return true;
    }

    public override void Apply(Farmer farmer)
    {
        base.Apply(farmer);
        this.Refresh(farmer, force: true);
    }

    public override void Unapply(Farmer farmer)
    {
        base.Unapply(farmer);
        farmer.buffs.Remove(BuffId);
        if (farmer.IsLocalPlayer)
            Ghost.SeenTick = -1000;
    }

    public override void Update(Farmer farmer, GameTime time, GameLocation location)
    {
        if (!farmer.IsLocalPlayer)
            return;
        Ghost.SeenTick = Game1.ticks;
        Ghost.Level = this.Level;
        Ghost.Hue = this.Hue;
        this.Refresh(farmer, force: false);
    }

    /// <summary>Light Step: a short speed buff that is renewed while the trinket is worn, so nothing is left behind if it is taken off
    /// or the mod is removed.</summary>
    private void Refresh(Farmer farmer, bool force)
    {
        if (!force && farmer.buffs.IsApplied(BuffId) && Game1.ticks % 120 != 0)
            return;
        var effects = new BuffEffects();
        effects.Speed.Value = LanternStats.Speed(this.Level);
        var buff = new Buff(BuffId, "Hooded Lantern", "Hooded Lantern", 5000, Game1.buffsIcons, 9, effects, false, "Light Step", "The spirit keeps your feet light.")
        {
            visible = false
        };
        farmer.buffs.Apply(buff);
    }
}
