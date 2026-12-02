using StardewModdingAPI;

namespace RangeGuide;

public class ModConfig
{
    /// <summary>Press to show or hide every range which is switched on below.</summary>
    public SButton ToggleKey { get; set; } = SButton.M;

    public bool Sprinklers { get; set; } = true;
    public bool Scarecrows { get; set; } = true;
    public bool BeeHouses { get; set; } = true;
    public bool JunimoHuts { get; set; } = true;

    /// <summary>How strong the colour is, 10 to 90.</summary>
    public int Opacity { get; set; } = 35;
}
