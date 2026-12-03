namespace AllSeasonSeeds;

public class ModConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>How many days each season you may buy other seasons' stock. Once you buy something on a day, that day uses one.</summary>
    public int DaysPerSeason { get; set; } = 1;

    /// <summary>Say so on screen when Pierre's shop opens with other seasons' stock, or when this season's chance is used up.</summary>
    public bool ShowMessage { get; set; } = true;
}
