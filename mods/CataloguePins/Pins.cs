using System.Collections.Generic;

namespace CataloguePins;

/// <summary>The pinned items, newest first. Kept in SMAPI's own data folder, so it survives updating the mod and is the same in every save.</summary>
public class Pins
{
    public List<string> Items { get; set; } = new();

    public bool Has(string id) => this.Items.Contains(id);

    /// <summary>Returns true if it is now pinned.</summary>
    public bool Toggle(string id)
    {
        if (this.Items.Remove(id))
            return false;
        this.Items.Insert(0, id);
        return true;
    }

    /// <summary>Where an item sits in the pins (0 = newest), or int.MaxValue if it is not pinned.</summary>
    public int Rank(string id)
    {
        int index = this.Items.IndexOf(id);
        return index < 0 ? int.MaxValue : index;
    }
}
