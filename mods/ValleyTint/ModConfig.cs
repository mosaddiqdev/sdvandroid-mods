namespace ValleyTint;

public class ModConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>Natural, Toned Down, Earthy, Soft, Vibrant, Dusk or Custom.</summary>
    public string Look { get; set; } = "Natural";

    /// <summary>Used by the Custom look: colour strength and brightness, in percent (100 = the game's own).</summary>
    public int Saturation { get; set; } = 85;
    public int Brightness { get; set; } = 94;

    /// <summary>How far to go from the game's colours to the look, 0 to 100 percent.</summary>
    public int Strength { get; set; } = 100;

    /// <summary>Ground, paths, cliffs, water edges, the town and the beach.</summary>
    public bool Ground { get; set; } = true;

    /// <summary>Grass, tilled soil, trees and bushes.</summary>
    public bool Plants { get; set; } = true;

    /// <summary>Say how many pictures were recoloured: a message on screen when a day starts, and lines in the SMAPI log.</summary>
    public bool ShowMessage { get; set; } = true;
}
