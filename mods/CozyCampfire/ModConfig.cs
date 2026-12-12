namespace CozyCampfire;

public class ModConfig
{
    /// <summary>How many times a day you can rest by a campfire, all campfires together.</summary>
    public int RestsPerDay { get; set; } = 2;

    /// <summary>What one rest gives back, as a percent of your most energy and most health.</summary>
    public int EnergyPercent { get; set; } = 20;
    public int HealthPercent { get; set; } = 10;

    /// <summary>What one rest gives back at night (after 6 pm), in the rain, snow or winter, when a fire is worth more.</summary>
    public int ColdEnergyPercent { get; set; } = 30;
    public int ColdHealthPercent { get; set; } = 15;

    /// <summary>How much game time one rest takes, in minutes (a multiple of 10).</summary>
    public int RestMinutes { get; set; } = 30;

    /// <summary>Saves the game's campfire picture in your Download folder each time a save is loaded, so it can be edited. Turn off when you have it.</summary>
    public bool DumpCampfireArt { get; set; } = true;

    /// <summary>The log seats and glow on a campfire that has rests left.</summary>
    public bool ShowExtraLook { get; set; } = true;
}
