using System;
using Microsoft.Xna.Framework;
using StardewValley;

namespace BuilderView;

/// <summary>
/// A free camera: the view stops following the player and moves with your finger. The player's controls are held while it is
/// on, so dragging can't walk, swing a tool or open anything.
/// </summary>
internal static class Camera
{
    private static Point? lastTouch;
    private static bool holding;

    public static void Start()
    {
        Look.Camera = true;
        Game1.viewportFreeze = true;
        Game1.freezeControls = true;
        lastTouch = null;
    }

    public static void Stop()
    {
        if (!Look.Camera)
            return;
        Look.Camera = false;
        holding = false;
        lastTouch = null;
        Game1.viewportFreeze = false;
        Game1.freezeControls = false;
    }

    /// <summary>A finger went down somewhere which isn't a button.</summary>
    public static void Press() => holding = true;

    /// <summary>Called every frame: move the view by how far the finger moved.</summary>
    public static void Tick(bool fingerDown)
    {
        if (!Look.Camera)
            return;
        if (!fingerDown)
        {
            holding = false;
            lastTouch = null;
            return;
        }
        if (!holding)
            return;

        var now = new Point(Game1.getMouseX(false), Game1.getMouseY(false));
        if (lastTouch is Point before)
        {
            float zoom = Math.Max(0.05f, Game1.options.zoomLevel);
            var view = Game1.viewport;
            view.X -= (int)Math.Round((now.X - before.X) / zoom);
            view.Y -= (int)Math.Round((now.Y - before.Y) / zoom);
            Game1.viewport = view;
            Game1.clampViewportToGameMap();
            Game1.currentViewportTarget = new Vector2(Game1.viewport.X, Game1.viewport.Y);
        }
        lastTouch = now;
    }
}
