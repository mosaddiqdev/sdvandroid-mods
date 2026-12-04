using StardewModdingAPI;

namespace GiftPlanner;

public class ModConfig
{
    /// <summary>A button on the game screen which opens the planner.</summary>
    public bool ShowButton { get; set; } = true;
    public SButton OpenKey { get; set; } = SButton.None;
    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 42;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;

    /// <summary>An item is only listed if you own at least this many (not counting ones set aside for other villagers).</summary>
    public int MinimumOwned { get; set; } = 2;

    /// <summary>Give the planned gifts each morning. Off keeps the plan but sends nothing.</summary>
    public bool AutoGive { get; set; } = true;
}
