namespace CataloguePins;

public class ModConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>Pinned items go to the top of the list. Off keeps the stars but not the moving.</summary>
    public bool PinnedFirst { get; set; } = true;

    /// <summary>Also use it in other shops (Robin, Pierre ...), not only the catalogues.</summary>
    public bool AllShops { get; set; } = false;

    /// <summary>Where the star sits on each item's row: its size, and how far it is from the right edge and the top of the row.</summary>
    public int StarSize { get; set; } = 40;
    public int StarFromRight { get; set; } = 150;
    public int StarFromTop { get; set; } = 6;
}
