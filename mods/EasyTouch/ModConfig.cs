namespace EasyTouch;

public class ModConfig
{
    public bool ShowInfo { get; set; } = true;          // item details on one tap
    public bool ShowSplit { get; set; } = true;         // -5 -1 +1 +5 Half All
    public bool ShowMove { get; set; } = true;
    public bool ShowDrop { get; set; } = true;
    public string BarPosition { get; set; } = "Auto";   // Auto, Top, Bottom

    public bool ShowToggleButton { get; set; } = true;  // the Junimo
    public string ToggleHides { get; set; } = "Both";    // Both, Details, Split
    public bool ToggledOff { get; set; }
    public int ButtonX { get; set; } = -1;              // percent of screen; -1 = in the buttons beside the bag
    public int ButtonY { get; set; } = -1;

    public bool DoubleTapMove { get; set; } = true;
    public int DoubleTapMs { get; set; } = 400;

    public bool QuantityButtons { get; set; } = true;   // shop and crafting

    // the toolbar while playing
    public bool TwelveSlotToolbar { get; set; } = true;

    internal bool InfoOn => this.ShowInfo && !(this.ToggledOff && this.ToggleHides is "Both" or "Details");
    internal bool BarOn => !(this.ToggledOff && this.ToggleHides is "Both" or "Split");
}
