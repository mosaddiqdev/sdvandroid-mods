namespace GhostFriend;

internal class ModConfig
{
    /// <summary>Debug: give the farmer one trinket slot even without the Combat Mastery reward, so the trinket can be tried. Turn it off
    /// (false) to take the slot away again, unless it was earned.</summary>
    public bool DebugTrinketSlot { get; set; } = true;
}
