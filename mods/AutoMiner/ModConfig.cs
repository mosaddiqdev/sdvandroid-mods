using StardewModdingAPI;

namespace AutoMiner;

internal class ModConfig
{
    public bool ShowButton { get; set; } = true;

    /// <summary>One key which opens the panel, or stops the miner while it runs. N is not used by the game's own controls.</summary>
    public SButton OpenKey { get; set; } = SButton.N;

    public int ButtonX { get; set; } = 2;
    public int ButtonY { get; set; } = 46;
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;

    // what to mine
    public bool Ores { get; set; } = true;
    public bool Gems { get; set; } = true;
    public bool Boulders { get; set; } = true;
    public bool Stone { get; set; }
    public bool Crates { get; set; } = true;
    public bool Forage { get; set; } = true;

    // help
    public bool EatWhenLow { get; set; } = true;
    public int EatAt { get; set; } = 40;
    /// <summary>On: hit monsters which come close. Off: stand still until the player has dealt with them.</summary>
    public bool FightMonsters { get; set; } = true;
    public bool GoDown { get; set; }
}
