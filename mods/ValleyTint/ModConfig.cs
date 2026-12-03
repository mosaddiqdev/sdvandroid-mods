namespace ValleyTint;

public class ModConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>Earthy, Soft, Vibrant or Dusk.</summary>
    public string Look { get; set; } = "Earthy";

    /// <summary>How far to go from the game's colours to the look, 0 to 100 percent.</summary>
    public int Strength { get; set; } = 100;

    /// <summary>Ground, paths, cliffs, water edges, the town and the beach.</summary>
    public bool Ground { get; set; } = true;

    /// <summary>Grass, tilled soil, trees and bushes.</summary>
    public bool Plants { get; set; } = true;
}
