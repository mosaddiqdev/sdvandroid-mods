using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

/// <summary>
/// A small flying friend of our own that keeps the farmer company while Autopilot works. Its picture is companion.png: four
/// wing-flap frames, 16x16 each. It is drawn in the world (so it sits behind menus and moves with the camera), follows on a
/// soft spring with a slow drift and bob, flaps faster when it has to hurry, and fades in and out.
/// </summary>
internal class Buddy
{
    private const int Frame = 24;
    private const int Frames = 8;
    private bool faceRight = true;
    private const float Scale = 3f;

    private readonly Texture2D sheet;
    private Vector2 pos, vel;
    private float alpha;
    private int age;
    private int trailTick;
    private GameLocation? where;
    private readonly List<(Vector2 At, int Life)> sparks = new();
    private readonly Random rng = new();

    public Buddy(Texture2D sheet) => this.sheet = sheet;

    public void Update(bool wanted)
    {
        Farmer p = Game1.player;
        if (!Context.IsWorldReady || p == null || Game1.currentLocation == null)
            return;
        if (!wanted && this.alpha <= 0f)
        {
            this.where = null;
            this.sparks.Clear();
            return;
        }

        this.age++;
        Vector2 home = new(p.Position.X + 32, p.Position.Y - 118);   // a little above the hat
        Vector2 drift = new((float)Math.Cos(this.age * 0.021) * 34, (float)Math.Sin(this.age * 0.033) * 8);
        float side = 0;
        Vector2 target = home + drift + new Vector2(side, 0);

        if (this.where != Game1.currentLocation || Vector2.DistanceSquared(this.pos, target) > 900f * 900f || this.alpha <= 0f && wanted)
        {
            this.where = Game1.currentLocation;
            this.pos = target + new Vector2(0, -30);
            this.vel = Vector2.Zero;
        }

        this.vel += (target - this.pos) * 0.012f;
        this.vel *= 0.90f;
        this.pos += this.vel;

        this.alpha = MathHelper.Clamp(this.alpha + (wanted ? 0.04f : -0.04f), 0f, 1f);

        if (this.alpha > 0.3f && ++this.trailTick % 7 == 0)
            this.sparks.Add((this.pos + new Vector2(this.rng.Next(-6, 7), this.rng.Next(4, 14)), 28));
        for (int i = this.sparks.Count - 1; i >= 0; i--)
        {
            var (at, life) = this.sparks[i];
            if (life <= 1)
                this.sparks.RemoveAt(i);
            else
                this.sparks[i] = (at + new Vector2(0, 0.35f), life - 1);
        }
    }

    public void Draw(SpriteBatch b)
    {
        if (this.alpha <= 0f || this.where != Game1.currentLocation)
            return;
        Farmer p = Game1.player;

        // sorted just behind the farmer, so the farmer is never covered by it
        float depth = p.StandingPixel.Y / 10000f - 0.0006f;
        float speed = this.vel.Length();
        int per = speed > 2.2f ? 3 : speed > 0.8f ? 4 : 5;
        int frame = this.age / per % Frames;
        float bob = (float)Math.Sin(this.age * 0.09) * 3f;
        Vector2 at = this.pos + new Vector2(0, bob);
        float tilt = MathHelper.Clamp(this.vel.X * 0.05f, -0.2f, 0.2f);
        if (this.vel.X > 0.5f) this.faceRight = true;
        else if (this.vel.X < -0.5f) this.faceRight = false;
        else if (p.FacingDirection == 1) this.faceRight = true;
        else if (p.FacingDirection == 3) this.faceRight = false;
        int row = this.age % 210 < 8 ? 1 : 0;   // now and then it blinks

        // little gold sparks left behind
        foreach (var (s, life) in this.sparks)
        {
            Vector2 sl = Game1.GlobalToLocal(Game1.viewport, s);
            Color tint = (life % 2) == 0 ? new Color(226, 222, 242) : new Color(176, 168, 204);
            int size = life > 16 ? 6 : 4;   // pale dust drifting off the cloak
            b.Draw(Game1.staminaRect, new Rectangle((int)sl.X, (int)sl.Y, size, size), null,
                tint * (life / 28f * 0.85f * this.alpha), 0f, Vector2.Zero, SpriteEffects.None, depth - 0.0002f);
        }

        // shadow on the ground, smaller the higher it flies
        float ground = p.Position.Y + 72;
        float height = Math.Max(0f, ground - at.Y);
        float shadowScale = MathHelper.Clamp(3.2f - height / 90f, 1.2f, 3.2f);
        Vector2 sh = Game1.GlobalToLocal(Game1.viewport, new Vector2(at.X, ground));
        b.Draw(Game1.shadowTexture, sh, null, Color.White * (0.55f * this.alpha), 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), shadowScale, SpriteEffects.None, depth - 0.0004f);

        // a soft violet glow that breathes
        Vector2 gl = Game1.GlobalToLocal(Game1.viewport, at);
        float breathe = 0.75f + 0.25f * (float)Math.Sin(this.age * 0.12);
        for (int i = 0; i < 3; i++)
        {
            int r = 26 + i * 18;
            b.Draw(Game1.staminaRect, new Rectangle((int)gl.X - r / 2, (int)gl.Y - r / 2, r, r), null,
                new Color(190, 180, 255) * (0.07f * breathe * this.alpha), 0f, Vector2.Zero, SpriteEffects.None, depth - 0.0003f);
        }

        // the buddy: faces the way it is drifting
        SpriteEffects flip = this.faceRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        Vector2 local = Game1.GlobalToLocal(Game1.viewport, at);
        b.Draw(this.sheet, local, new Rectangle(frame * Frame, row * Frame, Frame, Frame), Color.White * this.alpha, tilt,
            new Vector2(Frame / 2f, Frame / 2f), Scale, flip, depth);
    }
}
