using System.Collections.Generic;
using System.Linq;

namespace GiftPlanner;

/// <summary>One gift chosen for a villager.</summary>
public class Pick
{
    public string ItemId { get; set; } = "";   // the game's qualified id, like (O)74
    public int Quality { get; set; }
    public bool Sent { get; set; }
}

/// <summary>What you chose, kept in the save.</summary>
public class Plan
{
    public const int Slots = 2;   // the game lets a villager have 2 gifts a week

    /// <summary>Gifts are given each morning once this is on.</summary>
    public bool Active { get; set; }

    public Dictionary<string, List<Pick>> Picks { get; set; } = new();

    public List<Pick> For(string npc) => this.Picks.TryGetValue(npc, out var list) ? list : new List<Pick>();

    public int Planned => this.Picks.Values.Sum(list => list.Count);
    public int Sent => this.Picks.Values.Sum(list => list.Count(p => p.Sent));
    public int Waiting => this.Planned - this.Sent;

    public void Add(string npc, Pick pick)
    {
        if (!this.Picks.TryGetValue(npc, out var list))
            this.Picks[npc] = list = new List<Pick>();
        if (list.Count < Slots)
            list.Add(pick);
    }

    public void Remove(string npc, Pick pick)
    {
        if (!this.Picks.TryGetValue(npc, out var list))
            return;
        list.Remove(pick);
        if (list.Count == 0)
            this.Picks.Remove(npc);
    }

    /// <summary>How many of an item are set aside for gifts which are not given yet.</summary>
    public int Reserved(string itemId, int quality, string? exceptNpc = null) =>
        this.Picks.Where(p => p.Key != exceptNpc)
            .Sum(p => p.Value.Count(x => !x.Sent && x.ItemId == itemId && x.Quality == quality));
}
