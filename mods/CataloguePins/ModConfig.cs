namespace CataloguePins;

public class ModConfig
{
    public bool Enabled { get; set; } = true;

    /// <summary>Pinned items go to the top of the list. Off keeps the stars but not the moving.</summary>
    public bool PinnedFirst { get; set; } = true;

    /// <summary>Also use it in other shops (Robin, Pierre ...), not only the catalogues.</summary>
    public bool AllShops { get; set; } = false;

    /// <summary>Where the star sits on each item's row: its size, and how far it is from the right edge, and a nudge up or down from the middle of the row.</summary>
    public int StarSize { get; set; } = 40;
    public int StarFromRight { get; set; } = 150;
    public int StarMoveDown { get; set; }   // the star is centred on the row; this nudges it

    /// <summary>A search box on the shop screen, placed relative to the item list (percent of the list's height).</summary>
    public bool SearchBox { get; set; } = true;
    public int SearchFromList { get; set; } = 12;
    public int SearchFromBottom { get; set; } = 26;
}
