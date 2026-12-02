using StardewModdingAPI;

namespace PathGuide;

public class ModConfig
{
    /// <summary>Press to show or hide the villagers' paths.</summary>
    public SButton ToggleKey { get; set; } = SButton.N;

    /// <summary>How strong the colour is, 10 to 90.</summary>
    public int Opacity { get; set; } = 45;

    /// <summary>Paths of earlier days stay on the guide this many days (0 = only today's paths).</summary>
    public int RememberDays { get; set; } = 28;
}
