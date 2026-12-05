using StardewModdingAPI;

namespace PocketNotes;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;
    public SButton OpenKey { get; set; } = SButton.None;
    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 58;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;

    /// <summary>How big the text is on the page, in percent.</summary>
    public int TextSize { get; set; } = 115;
}
