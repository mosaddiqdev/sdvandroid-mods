using System;
using Microsoft.Xna.Framework;
using StardewValley;

namespace BuilderView;

/// <summary>
/// A free camera: the view stops following the player and moves with your finger. While it is on, the finger press is kept
/// from the game (the caller suppresses it), so dragging can't walk or swing a tool.
/// Not Game1.freezeControls: that makes the game stop drawing its HUD and would hide this mod's own bar.
/// </summary>
internal static class Camera
{
    private static Vector2? last;
    private static bool holding;

    public static void Start()
    {
        Look.Camera = true;
        Game1.viewportFreeze = true;   // the game stops moving the view by itself
        last = null;
        holding = false;
    }

    public static void Stop()
    {
        if (!Look.Camera)
            return;
        Look.Camera = false;
        holding = false;
        last = null;
        Game1.viewportFreeze = false;
    }

    /// <summary>A finger went down somewhere which isn't a button (screen pixels).</summary>
    public static void Press(Vector2 screen)
    {
        holding = true;
        last = screen;
    }

    /// <summary>Called every frame with where the finger is (screen pixels) and whether it is down.</summary>
    public static void Tick(bool fingerDown, Vector2 screen)
    {
        if (!Look.Camera)
            return;
        if (!fingerDown)
        {
            holding = false;
            last = null;
            return;
        }
        if (!holding)
            return;

        if (last is Vector2 before)
        {
            // screen pixels to world pixels is a division by the zoom
            float zoom = Math.Max(0.05f, Game1.options.zoomLevel);
            var view = Game1.viewport;
            view.X -= (int)Math.Round((screen.X - before.X) / zoom);
            view.Y -= (int)Math.Round((screen.Y - before.Y) / zoom);
            Game1.viewport = view;
            Game1.clampViewportToGameMap();
            Game1.currentViewportTarget = new Vector2(Game1.viewport.X, Game1.viewport.Y);
        }
        last = screen;
    }
}
