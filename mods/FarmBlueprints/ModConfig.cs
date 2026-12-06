using StardewModdingAPI;

namespace FarmBlueprints;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;
    public SButton OpenKey { get; set; } = SButton.None;
    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 58;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;
    public int GhostStrength { get; set; } = 55;   // how solid the see-through copy is, in percent
    public bool ShowDone { get; set; } = false;    // also draw the pieces which are already in place
}
