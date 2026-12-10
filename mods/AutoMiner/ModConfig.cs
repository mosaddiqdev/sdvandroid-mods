using StardewModdingAPI;

namespace AutoMiner;

internal class ModConfig
{
    public bool ShowButton { get; set; } = false;

    /// <summary>One key which opens the panel, or stops the miner while it runs. N is not used by the game's own controls.</summary>
    public SButton OpenKey { get; set; } = SButton.N;

    /// <summary>One key which starts the miner with the saved settings, or stops it. K is not used by the game's own controls.</summary>
    public SButton StartKey { get; set; } = SButton.K;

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

    // farm work, anywhere (the farm, the mountains, the mines)
    public bool Trees { get; set; }
    public bool Stumps { get; set; } = true;
    public bool Water { get; set; } = true;

    // help
    public bool EatWhenLow { get; set; } = true;
    /// <summary>Eat when health or energy falls to this percent: 1, 5 or 25.</summary>
    public int EatAt { get; set; } = 25;

    /// <summary>Stop by itself at this time (game clock, 2500 = 1 AM). The farmer passes out at 2600.</summary>
    public bool StopAtTime { get; set; } = true;
    public int StopTime { get; set; } = 2500;
    /// <summary>On: hit monsters which come close. Off: stand still until the player has dealt with them.</summary>
    public bool FightMonsters { get; set; } = true;
    public bool GoDown { get; set; }

    /// <summary>Once everything else is done, go after the monsters on the floor and kill them (needs FightMonsters).</summary>
    public bool HuntMonsters { get; set; }

    /// <summary>Do not fight mummies and armored bugs: just walk past them.</summary>
    /// <summary>A little fairy (the game's own companion) flies along while Autopilot runs.</summary>
    public bool Fairy { get; set; } = true;

    public bool AvoidTough { get; set; } = true;

    /// <summary>Debug: how many game ticks (60 = one second) to stand still after breaking something, so its drops can be picked up.</summary>
    public int WaitTicks { get; set; } = 30;
}
