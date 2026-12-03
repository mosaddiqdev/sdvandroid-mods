using StardewModdingAPI;

namespace WalnutRecount;

public class ModConfig
{
    /// <summary>Recount at the start of every day. Off by default: a recount is only needed once if the count is wrong.</summary>
    public bool RecountEachDay { get; set; }

    /// <summary>Mark bushes and dig spots which still hold a walnut when you are near them.</summary>
    public bool ShowMarkers { get; set; }
    public int MarkerRange { get; set; } = 12;   // tiles; 0 = the whole place
    public SButton MarkerKey { get; set; } = SButton.None;

    /// <summary>A button which opens the walnut tracker.</summary>
    public bool ShowTrackerButton { get; set; } = true;

    /// <summary>A key which opens the tracker (None = off).</summary>
    public SButton TrackerKey { get; set; } = SButton.None;

    /// <summary>A button on the game screen (once you have found a golden walnut). Tap it to recount.</summary>
    public bool ShowButton { get; set; } = true;
    public int ButtonX { get; set; } = 2;      // percent of screen width
    public int ButtonY { get; set; } = 30;     // percent of screen height
    public int ButtonSize { get; set; } = 100; // percent
    public int ButtonOpacity { get; set; } = 100;

    /// <summary>A second button which gives free golden walnuts to spend (a cheat, host only).</summary>
    public bool ShowAddButton { get; set; } = true;
    public int WalnutsPerTap { get; set; } = 10;

    /// <summary>A key which recounts (None = off). Custom Keys can press it for you.</summary>
    public SButton RecountKey { get; set; } = SButton.None;
}
