using StardewModdingAPI;

namespace BuilderView;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;
    public SButton OpenKey { get; set; } = SButton.None;
    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 46;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;

    /// <summary>How far out you may zoom, in percent (the phone's own limit is about 58% on a wide screen).</summary>
    public int ZoomOutLimit { get; set; } = 20;

    public int GridStrength { get; set; } = 40;

    /// <summary>Kept between sessions, so animals which were told to stay in stay in.</summary>
    public bool KeepAnimalsInside { get; set; } = false;
}
