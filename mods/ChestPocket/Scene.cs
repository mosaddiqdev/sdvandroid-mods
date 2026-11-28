using StardewValley;

namespace ChestPocket;

internal static class Scene
{
    /// <summary>
    /// Whether a cutscene, festival, night event, fade or similar is running. The game hides its own toolbar then, but still
    /// calls the mods' draw hook, and SMAPI's "player is free" check counts festivals as free. So check the game directly.
    /// </summary>
    public static bool Busy =>
        Game1.eventUp
        || Game1.currentLocation?.currentEvent != null
        || Game1.farmEvent != null
        || Game1.currentMinigame != null
        || Game1.globalFade
        || (Game1.fadeToBlack && Game1.fadeToBlackAlpha > 0f)
        || Game1.isWarping
        || Game1.newDay
        || Game1.freezeControls
        || !Game1.displayHUD
        || Game1.game1.takingMapScreenshot;   // keep our buttons out of screenshots
}
