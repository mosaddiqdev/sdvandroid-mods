using StardewModdingAPI;

namespace WalnutRecount;

public class ModConfig
{
    /// <summary>Recount at the start of every day. Off by default: a recount is only needed once if the count is wrong.</summary>
    public bool RecountEachDay { get; set; }

    /// <summary>A key which recounts (None = off). Custom Keys can press it for you.</summary>
    public SButton RecountKey { get; set; } = SButton.None;
}
