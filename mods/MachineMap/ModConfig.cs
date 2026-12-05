using StardewModdingAPI;

namespace MachineMap;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;
    public SButton OpenKey { get; set; } = SButton.None;      // opens the machine screen
    public SButton ShadeKey { get; set; } = SButton.None;     // shades the machines where you are, without opening the screen
    public int ButtonX { get; set; } = 2;      // percent of the screen width
    public int ButtonY { get; set; } = 66;     // percent of the screen height
    public int ButtonSize { get; set; } = 100;
    public int ButtonOpacity { get; set; } = 100;
    public int ShadeStrength { get; set; } = 30;   // how strongly a machine's tile is coloured, in percent
}
