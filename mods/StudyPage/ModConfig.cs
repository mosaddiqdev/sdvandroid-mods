using StardewModdingAPI;

namespace StudyPage;

public class ModConfig
{
    /// <summary>The key which opens (and closes) the page. None = off. Custom Keys can press it for you.</summary>
    public SButton OpenKey { get; set; } = SButton.U;

    /// <summary>How big the text is, in percent.</summary>
    public int TextSize { get; set; } = 115;
}
