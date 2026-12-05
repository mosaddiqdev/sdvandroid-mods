using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace MachineMap;

/// <summary>Colours each machine's tile in the place you are in: green ready, amber working, blue empty.</summary>
internal class Shade
{
    private const int AskEvery = 20;

    private List<Machine> machines = new();
    private GameLocation? lookedAt;
    private int age;

    public bool On { get; private set; }

    /// <summary>When set, only this kind of machine is shaded.</summary>
    public string? Only { get; private set; }

    /// <summary>Where the "tap to hide" pill was drawn, so a tap on it can switch the shading off.</summary>
    public Rectangle Pill { get; private set; }

    public void Show(string? only)
    {
        this.On = true;
        this.Only = only;
        this.lookedAt = null;
    }

    public void Hide()
    {
        this.On = false;
        this.Pill = Rectangle.Empty;
    }

    private void Look()
    {
        if (Game1.currentLocation != this.lookedAt || ++this.age >= AskEvery)
        {
            this.lookedAt = Game1.currentLocation;
            this.age = 0;
            this.machines = Census.Here().Where(m => this.Only == null || m.Id == this.Only).ToList();
        }
    }

    public void DrawWorld(SpriteBatch b, int strength)
    {
        if (!this.On || Game1.currentLocation == null)
            return;
        this.Look();

        var view = Game1.viewport;
        float zoom = Math.Max(0.1f, Math.Min(1f, Game1.options.zoomLevel));
        float wide = Game1.graphics.GraphicsDevice.Viewport.Width / zoom + 128, high = Game1.graphics.GraphicsDevice.Viewport.Height / zoom + 128;
        float fill = Math.Clamp(strength, 5, 80) / 100f;
        float pulse = 0.65f + 0.35f * (float)Math.Sin(Game1.ticks / 14.0);   // "ready" breathes so it is easy to find

        foreach (Machine m in this.machines)
        {
            int x = m.Tile.X * 64 - view.X, y = m.Tile.Y * 64 - view.Y;
            if (x < -64 || y < -64 || x > wide || y > high)
                continue;
            Color color = Colors.Of(m.Status);
            float edge = m.Status == Status.Ready ? pulse : 0.9f;
            b.Draw(Game1.staminaRect, new Rectangle(x, y, 64, 64), color * fill);
            b.Draw(Game1.staminaRect, new Rectangle(x, y, 64, 4), color * edge);
            b.Draw(Game1.staminaRect, new Rectangle(x, y + 60, 64, 4), color * edge);
            b.Draw(Game1.staminaRect, new Rectangle(x, y + 4, 4, 56), color * edge);
            b.Draw(Game1.staminaRect, new Rectangle(x + 60, y + 4, 4, 56), color * edge);
        }
    }

    /// <summary>A small pill at the top of the screen: the three colours, and how to turn it off.</summary>
    public void DrawLegend(SpriteBatch b)
    {
        if (!this.On)
            return;

        string[] words = { "ready", "working", "empty" };
        Status[] states = { Status.Ready, Status.Working, Status.Empty };
        const float Scale = 0.9f;
        int width = 28, height = 52;
        foreach (string w in words)
            width += 22 + Ui.TextWidth(w, Scale) + 22;
        string tail = "tap to hide";
        width += Ui.TextWidth(tail, Scale) + 8;

        Rectangle view = UiView.Rect;
        var pill = new Rectangle(view.Width / 2 - width / 2, 12, width, height);
        this.Pill = pill;
        Ui.Round(b, pill, Color.Black * 0.62f);
        int x = pill.X + 28;
        for (int i = 0; i < 3; i++)
        {
            Ui.Round(b, new Rectangle(x, pill.Center.Y - 7, 14, 14), Colors.Of(states[i]));
            int w = Ui.TextWidth(words[i], Scale);
            Ui.Text(b, new Rectangle(x + 22, pill.Y, w + 4, height), words[i], Color.White, scale: Scale);
            x += 22 + w + 22;
        }
        Ui.Text(b, new Rectangle(x, pill.Y, Ui.TextWidth(tail, Scale) + 4, height), tail, Color.White * 0.6f, scale: Scale);
    }
}
