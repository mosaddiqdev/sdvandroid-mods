namespace TailorPreview;

public class ModConfig
{
    public bool ShowButton { get; set; } = true;

    /// <summary>When a recipe can make several things at random, the sewing machine makes the one you picked in the preview.</summary>
    public bool ChooseResult { get; set; } = true;

    public int ButtonNudgeX { get; set; }
    public int ButtonNudgeY { get; set; }
}
