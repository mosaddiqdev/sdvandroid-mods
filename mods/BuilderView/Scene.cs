using StardewValley;

namespace BuilderView;

internal static class Scene
{
    /// <summary>
    /// Whether a cutscene, festival, night event, fade or similar is running. The game hides its own toolbar then, but still
    /// calls the mods' draw hook, and SMAPI's "player is free" check counts festivals as free. So check the game directly.
    /// </summary>
    public static bool Busy => HudHidden
        || Game1.globalFade
        || (Game1.fadeToBlack && Game1.fadeToBlackAlpha > 0f)
        || Game1.isWarping
        || Game1.newDay
        || Game1.freezeControls;

    /// <summary>
    /// Whether the game itself is not drawing its toolbar. Fades are not counted here: the game draws its toolbar first and
    /// lays a black fade over it, which is what makes it fade in and out. Drawing our icons at the same step gives the same fade.
    /// </summary>
    public static bool HudHidden =>
        Game1.eventUp
        || Game1.currentLocation?.currentEvent != null
        || Game1.farmEvent != null
        || Game1.currentMinigame != null
        || (!Game1.displayHUD && !Look.Clean)   // clean view hides the game's own HUD on purpose
        || Game1.gameMode != 3
        || Game1.panMode
        || Game1.game1.takingMapScreenshot;   // keep our buttons out of screenshots
}
