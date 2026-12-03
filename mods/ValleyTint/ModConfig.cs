namespace ValleyTint;

public class ModConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>How far to go from the game's colours to the look, 0 to 100 percent.</summary>
    public int Strength { get; set; } = 100;

    /// <summary>Say how many pictures were recoloured: a message on screen when a day starts, and lines in the SMAPI log.</summary>
    public bool ShowMessage { get; set; } = true;
}
