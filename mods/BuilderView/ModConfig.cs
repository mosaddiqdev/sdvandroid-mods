using StardewModdingAPI;

namespace BuilderView;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;
    /// <summary>One key which shows or hides the panel. B is not used by the game's own controls (they use A C D E F M S T V W X Y, Tab, Esc, Shift, 0-9, - = and /).</summary>
    public SButton OpenKey { get; set; } = SButton.B;
    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 46;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;

    /// <summary>How far out you may zoom, in percent (the phone's own limit is about 58% on a wide screen).</summary>
    public int ZoomOutLimit { get; set; } = 20;

    /// <summary>
    /// The biggest picture, in pixels, the game may draw the world into (screen size divided by zoom). Zooming out further
    /// needs a bigger picture, which needs more memory: 8192 is a picture of about 120 MB on a wide phone screen.
    /// </summary>
    public int MaxWorldPicture { get; set; } = 8192;

    public int GridStrength { get; set; } = 40;

    /// <summary>Kept between sessions, so animals which were told to stay in stay in.</summary>
    public bool KeepAnimalsInside { get; set; } = false;
}
