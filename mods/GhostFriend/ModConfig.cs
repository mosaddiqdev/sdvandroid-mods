namespace GhostFriend;

internal class ModConfig
{
    /// <summary>Debug: give the farmer one trinket slot even without the Combat Mastery reward, so the trinket can be tried. Turn it off
    /// (false) to take the slot away again, unless it was earned.</summary>
    public bool DebugTrinketSlot { get; set; } = true;

    /// <summary>Set this to true, load your save once, then remove the mod. The lantern trinket (worn, in your bag or in chests) and
    /// the debug slot are taken away, so nothing of the mod is left in the save. A mod cannot clean up after it is gone.</summary>
    public bool RemoveEverythingBeforeUninstall { get; set; } = false;
}
