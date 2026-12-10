using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace GhostFriend;

/// <summary>The hooded spirit that floats beside the farmer while its trinket is worn. It follows on a soft spring with a slow drift
/// and bob, faces the way it moves, blinks now and then, and fades in and out. It is drawn in the world, just behind the farmer.</summary>
internal class Ghost
{
    private const float Scale = 2f;

    /// <summary>The last tick the trinket said it was worn.</summary>
    public static int SeenTick = -1000;

    private readonly Texture2D sheet;
    private Vector2 pos, vel;
    private float alpha;
    private int age;
    private bool faceRight = true;
    private GameLocation? where;

    public Ghost(Texture2D sheet) => this.sheet = sheet;

    public void Update()
    {
        bool wanted = Game1.ticks - SeenTick < 5;
        Farmer p = Game1.player;
        if (p == null || Game1.currentLocation == null)
            return;
        if (!wanted && this.alpha <= 0f)
        {
            this.where = null;
            return;
        }

        this.age++;
        Vector2 target = new Vector2(p.Position.X + 32, p.Position.Y - 112)
            + new Vector2((float)Math.Cos(this.age * 0.021) * 34, (float)Math.Sin(this.age * 0.033) * 8);

        if (this.where != Game1.currentLocation || Vector2.DistanceSquared(this.pos, target) > 900f * 900f || (this.alpha <= 0f && wanted))
        {
            this.where = Game1.currentLocation;
            this.pos = target + new Vector2(0, -30);
            this.vel = Vector2.Zero;
        }

        this.vel += (target - this.pos) * 0.012f;
        this.vel *= 0.90f;
        this.pos += this.vel;
        this.alpha = MathHelper.Clamp(this.alpha + (wanted ? 0.04f : -0.04f), 0f, 1f);
    }

    public void Draw(SpriteBatch b)
    {
        if (this.alpha <= 0f || this.where != Game1.currentLocation)
            return;
        Farmer p = Game1.player;

        float speed = this.vel.Length();
        int per = speed > 2.2f ? 3 : speed > 0.8f ? 4 : 6;
        int frame = this.age / per % GhostArt.Frames;
        int row = this.age % 230 < 8 ? 1 : 0;
        float bob = (float)Math.Sin(this.age * 0.07) * 4f;
        Vector2 at = this.pos + new Vector2(0, bob);
        float tilt = MathHelper.Clamp(this.vel.X * 0.04f, -0.18f, 0.18f);
        if (this.vel.X > 0.5f) this.faceRight = true;
        else if (this.vel.X < -0.5f) this.faceRight = false;
        else if (p.FacingDirection == 1) this.faceRight = true;
        else if (p.FacingDirection == 3) this.faceRight = false;

        // just behind the farmer in the draw order, so it never covers them
        float depth = p.StandingPixel.Y / 10000f - 0.0006f;

        float ground = p.Position.Y + 72;
        float height = Math.Max(0f, ground - at.Y);
        float shadowScale = MathHelper.Clamp(3.0f - height / 90f, 1.0f, 3.0f);
        Vector2 sh = Game1.GlobalToLocal(Game1.viewport, new Vector2(at.X, ground));
        b.Draw(Game1.shadowTexture, sh, null, Color.White * (0.5f * this.alpha), 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), shadowScale, SpriteEffects.None, depth - 0.0004f);

        Vector2 local = Game1.GlobalToLocal(Game1.viewport, at);
        b.Draw(this.sheet, local, new Rectangle(frame * GhostArt.Frame, row * GhostArt.Frame, GhostArt.Frame, GhostArt.Frame),
            Color.White * this.alpha, tilt, new Vector2(GhostArt.Frame / 2f, GhostArt.Frame / 2f), Scale,
            this.faceRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally, depth);
    }
}
