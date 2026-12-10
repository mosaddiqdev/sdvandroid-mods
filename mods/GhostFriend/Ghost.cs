using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Monsters;

namespace GhostFriend;

/// <summary>The hooded spirit that lives in the Hooded Lantern. It floats beside the farmer while the trinket is worn, carries a light,
/// and now and then goes to fetch something lying nearby (a dropped item, a piece of forage) and brings it back. Pictures: floating,
/// blinking, dashing, happy, alert (a monster is near), sleepy (the farmer has stood still for a while) and listening to music (it
/// wears headphones and nods when a song is playing).</summary>
internal class Ghost
{
    private const float Scale = 2f;
    private const string LightId = "You.GhostFriend_Light";

    // set by the trinket every tick it is worn
    public static int SeenTick = -1000;
    public static int Level = 1;
    public static int Hue;

    private enum Mode { Follow, Fetch, Carry }

    private static readonly Color[] Tints = { Color.White, new Color(212, 228, 255), new Color(255, 218, 204) };

    private readonly Texture2D sheet;
    private readonly Action<string> log;
    private Vector2 pos, vel;
    private float alpha;
    private int age;
    private bool faceRight = true;
    private GameLocation? where;

    private Mode mode = Mode.Follow;
    private int cooldown = 180;
    private int modeTicks;
    private Debris? carried;
    private Vector2 fetchAt;
    private SObjectRef? fetchObject;
    private readonly HashSet<object> skip = new();
    private int happyUntil, alertCheck;
    private bool alertNow, musicNow;
    private Vector2 lastPlayer;
    private int stillTicks;
    private bool broken;
    private readonly List<(Vector2 At, Vector2 V, int Life)> sparks = new();
    private readonly Random rng = new();

    /// <summary>Where a forage fetch is aimed.</summary>
    private sealed class SObjectRef
    {
        public StardewValley.Object Item = null!;
        public Vector2 Tile;
    }

    public Ghost(Texture2D sheet, Action<string> log)
    {
        this.sheet = sheet;
        this.log = log;
    }

    public void Update()
    {
        bool wanted = Game1.ticks - SeenTick < 5;
        Farmer p = Game1.player;
        if (p == null || Game1.currentLocation == null)
            return;
        if (!wanted && this.alpha <= 0f)
        {
            this.where = null;
            this.Reset();
            this.RemoveLight();
            return;
        }

        this.age++;
        GameLocation loc = Game1.currentLocation;
        Vector2 home = new Vector2(p.Position.X + 32, p.Position.Y - 112)
            + new Vector2((float)Math.Cos(this.age * 0.021) * 34, (float)Math.Sin(this.age * 0.033) * 8);

        if (this.where != loc || Vector2.DistanceSquared(this.pos, home) > 900f * 900f || (this.alpha <= 0f && wanted))
        {
            this.where = loc;
            this.pos = home + new Vector2(0, -30);
            this.vel = Vector2.Zero;
            this.Reset();
        }

        // is the farmer standing still?  (then the spirit dozes off after a while)
        this.stillTicks = Vector2.DistanceSquared(p.Position, this.lastPlayer) < 0.25f ? this.stillTicks + 1 : 0;
        this.lastPlayer = p.Position;

        // a monster nearby makes it alert
        if (++this.alertCheck % 12 == 0)
        {
            this.alertNow = AnyMonsterNear(loc, p, 5 * 64);
            this.musicNow = MusicPlaying();
        }

        Vector2 target = home;
        float pull = 0.012f, damp = 0.90f;
        try
        {
            switch (this.mode)
            {
                case Mode.Follow:
                    if (wanted && !this.broken && --this.cooldown <= 0)
                        this.TryStartFetch(loc, p);
                    break;
                case Mode.Fetch:
                    target = this.fetchAt;
                    pull = 0.07f;
                    damp = 0.80f;
                    this.UpdateFetch(loc, p);
                    break;
                case Mode.Carry:
                    target = home;
                    pull = 0.05f;
                    damp = 0.82f;
                    this.UpdateCarry(loc, p);
                    break;
            }
        }
        catch (Exception ex)
        {
            this.broken = true;
            this.log("Spirit fetch stopped after an error: " + ex.Message);
            this.Reset();
        }

        this.vel += (target - this.pos) * pull;
        this.vel *= damp;
        this.pos += this.vel;
        this.alpha = MathHelper.Clamp(this.alpha + (wanted ? 0.04f : -0.04f), 0f, 1f);

        this.UpdateSparks();
        if (wanted && this.alpha > 0.05f)
            this.UpdateLight(loc);
        else
            this.RemoveLight();
    }

    private void Reset()
    {
        this.mode = Mode.Follow;
        this.carried = null;
        this.fetchObject = null;
        this.cooldown = 120;
        this.skip.Clear();
    }

    // ---- fetching ----------------------------------------------------------------------------------------------

    private static bool Free(Farmer p) =>
        p.CanMove && Game1.activeClickableMenu == null && !Game1.eventUp && !Game1.isFestival() && !Game1.killScreen && !p.UsingTool;

    /// <summary>The game's own test for "close enough to be pulled in by itself" (Debris.playerInRange).</summary>
    private static bool InReach(Vector2 chunk, Farmer p)
    {
        Point at = p.StandingPixel;
        int r = p.GetAppliedMagneticRadius() - 8;
        return Math.Abs(chunk.X + 32 - at.X) <= r && Math.Abs(chunk.Y + 32 - at.Y) <= r;
    }

    private void TryStartFetch(GameLocation loc, Farmer p)
    {
        this.cooldown = 30;   // look again soon if nothing is there
        if (!Free(p) || this.alpha < 0.9f)
            return;
        float range = LanternStats.Tiles(Level) * 64f;
        Vector2 me = p.Position + new Vector2(32, 32);

        // 1. something dropped, lying outside the pull of the farmer's own magnet
        Debris? bestDebris = null;
        float best = range;
        foreach (Debris d in loc.debris)
        {
            if (this.skip.Contains(d) || d.Chunks.Count == 0 || (d.item == null && string.IsNullOrEmpty(d.itemId.Value)))
                continue;
            if (d.timeSinceDoneBouncing < 800f)
                continue;
            Vector2 c = d.Chunks[0].position.Value;
            if (InReach(c, p))
                continue;
            float dist = Vector2.Distance(c + new Vector2(32, 32), me);
            if (dist < best && (d.item == null || p.couldInventoryAcceptThisItem(d.item)))
            {
                best = dist;
                bestDebris = d;
            }
        }
        if (bestDebris != null)
        {
            this.carried = bestDebris;
            this.fetchObject = null;
            this.fetchAt = bestDebris.Chunks[0].position.Value + new Vector2(32, 16);
            this.StartMode(Mode.Fetch);
            return;
        }

        // 2. a piece of forage (or a cave crystal) growing nearby
        SObjectRef? bestObj = null;
        best = range;
        foreach (var pair in loc.Objects.Pairs)
        {
            StardewValley.Object o = pair.Value;
            if (!o.IsSpawnedObject || this.skip.Contains(o))
                continue;
            float dist = Vector2.Distance(pair.Key * 64f + new Vector2(32, 32), me);
            if (dist < best && p.couldInventoryAcceptThisItem(o))
            {
                best = dist;
                bestObj = new SObjectRef { Item = o, Tile = pair.Key };
            }
        }
        if (bestObj != null)
        {
            this.carried = null;
            this.fetchObject = bestObj;
            this.fetchAt = bestObj.Tile * 64f + new Vector2(32, 0);
            this.StartMode(Mode.Fetch);
        }
    }

    private void StartMode(Mode m)
    {
        this.mode = m;
        this.modeTicks = 0;
    }

    private void UpdateFetch(GameLocation loc, Farmer p)
    {
        this.modeTicks++;
        bool ok = Free(p) || this.modeTicks < 5;
        // the target is gone (somebody picked it up) or it took too long: give up for now
        if (this.carried != null && (!loc.debris.Contains(this.carried) || this.carried.Chunks.Count == 0))
            ok = false;
        if (this.fetchObject != null && !(loc.Objects.TryGetValue(this.fetchObject.Tile, out var cur) && ReferenceEquals(cur, this.fetchObject.Item)))
            ok = false;
        if (!ok || this.modeTicks > 150)
        {
            this.GiveUp();
            return;
        }
        if (Vector2.Distance(this.pos, this.fetchAt) > 30f)
            return;

        // arrived
        this.Burst(this.pos, 8);
        if (this.carried != null)
        {
            this.StartMode(Mode.Carry);
            return;
        }
        if (this.fetchObject != null)
        {
            StardewValley.Object o = this.fetchObject.Item;
            bool took = o.checkForAction(p, false);
            if (!took && loc.Objects.ContainsKey(this.fetchObject.Tile))
                this.skip.Add(o);   // would not come (full backpack...): leave it
            this.fetchObject = null;
            this.Delivered();
        }
    }

    private void UpdateCarry(GameLocation loc, Farmer p)
    {
        this.modeTicks++;
        Debris? d = this.carried;
        if (d == null || !loc.debris.Contains(d) || d.Chunks.Count == 0 || this.modeTicks > 240)
        {
            this.GiveUp();
            return;
        }
        // the item rides along with the spirit
        foreach (Chunk c in d.Chunks)
        {
            c.position.Value = this.pos + new Vector2(-32, -8);
            c.xVelocity.Value = 0f;
            c.yVelocity.Value = 0f;
        }
        Vector2 me = p.Position + new Vector2(32, 0);
        if (Vector2.Distance(this.pos, me) < 90f)
        {
            // let go close to the farmer: the game's own magnet takes it from here
            foreach (Chunk c in d.Chunks)
                c.position.Value = p.Position + new Vector2(0, -8);
            this.carried = null;
            this.Burst(this.pos, 8);
            this.Delivered();
        }
    }

    private void GiveUp()
    {
        if (this.carried != null)
            this.skip.Add(this.carried);
        this.carried = null;
        this.fetchObject = null;
        this.StartMode(Mode.Follow);
        this.cooldown = 60;
    }

    private void Delivered()
    {
        this.StartMode(Mode.Follow);
        this.cooldown = LanternStats.Seconds(Level) * 60;
        this.happyUntil = this.age + 45;
    }

    /// <summary>Is a real song playing? The game's current track (Game1.currentSong) is a cue with a name. Silence, weather and ocean
    /// sounds and the cave's "ambient" tracks are not songs, so the spirit does not nod to those.</summary>
    private static bool MusicPlaying()
    {
        ICue? song = Game1.currentSong;
        if (song == null || !song.IsPlaying || Game1.options.musicVolumeLevel < 0.02f)
            return false;
        string name = song.Name ?? "";
        if (name.Length == 0 || name.Contains("ambient", StringComparison.OrdinalIgnoreCase))
            return false;
        return name is not ("none" or "silence" or "rain" or "ocean" or "wind" or "thunder");
    }

    private static bool AnyMonsterNear(GameLocation loc, Farmer p, float range)
    {
        foreach (NPC npc in loc.characters)
            if (npc is Monster m && !m.IsInvisible && m.Health > 0 && Vector2.Distance(m.Position, p.Position) < range)
                return true;
        return false;
    }

    // ---- light and sparks ---------------------------------------------------------------------------------------

    private void UpdateLight(GameLocation loc)
    {
        Vector2 at = this.pos + new Vector2(0, 8);
        if (!Game1.currentLightSources.ContainsKey(LightId))
            Game1.currentLightSources.Add(LightId, new LightSource(LightId, 1, at, LanternStats.Light(Level), Color.Black, LightSource.LightContext.None, 0L, null));
        Utility.repositionLightSource(LightId, at);
    }

    private void RemoveLight()
    {
        if (Game1.currentLightSources.ContainsKey(LightId))
            Utility.removeLightSource(LightId);
    }

    private void Burst(Vector2 at, int count)
    {
        for (int i = 0; i < count; i++)
        {
            double a = this.rng.NextDouble() * Math.PI * 2;
            float s = 0.6f + (float)this.rng.NextDouble() * 1.4f;
            this.sparks.Add((at + new Vector2(0, 6), new Vector2((float)Math.Cos(a) * s, (float)Math.Sin(a) * s - 0.4f), 26));
        }
    }

    private void UpdateSparks()
    {
        // a little dust follows the spirit while it moves
        if (this.alpha > 0.3f && this.vel.LengthSquared() > 1.5f && this.age % 3 == 0)
            this.sparks.Add((this.pos + new Vector2(this.rng.Next(-8, 9), this.rng.Next(4, 18)), new Vector2(0, 0.25f), 22));
        for (int i = this.sparks.Count - 1; i >= 0; i--)
        {
            var (at, v, life) = this.sparks[i];
            if (life <= 1)
                this.sparks.RemoveAt(i);
            else
                this.sparks[i] = (at + v, v * 0.94f, life - 1);
        }
    }

    // ---- drawing ------------------------------------------------------------------------------------------------

    public void Draw(SpriteBatch b)
    {
        if (this.alpha <= 0f || this.where != Game1.currentLocation)
            return;
        Farmer p = Game1.player;
        Color tint = Tints[Math.Clamp(Hue, 0, Tints.Length - 1)];

        float speed = this.vel.Length();
        bool moving = this.mode != Mode.Follow || speed > 2.4f;
        int row, frames, per;
        if (moving)
        {
            row = 2; frames = 6; per = 3;
        }
        else if (this.age < this.happyUntil)
        {
            row = 3; frames = 6; per = 6;
        }
        else if (this.alertNow)
        {
            row = 4; frames = 6; per = 5;
        }
        else if (this.musicNow)
        {
            row = 6; frames = 8; per = 5;   // nods to the song, about 90 beats a minute
        }
        else if (this.stillTicks > 600)
        {
            row = 5; frames = 6; per = 14;
        }
        else
        {
            frames = 12;
            per = speed > 0.8f ? 4 : 6;
            row = this.age % 230 < 9 ? 1 : 0;   // now and then it blinks
        }
        int frame = this.age / per % frames;

        float bob = (float)Math.Sin(this.age * 0.07) * (row == 5 ? 2f : 4f);
        Vector2 at = this.pos + new Vector2(0, bob);
        float tilt = MathHelper.Clamp(this.vel.X * 0.03f, -0.15f, 0.15f);
        if (this.vel.X > 0.5f) this.faceRight = true;
        else if (this.vel.X < -0.5f) this.faceRight = false;
        else if (this.mode == Mode.Follow)
        {
            if (p.FacingDirection == 1) this.faceRight = true;
            else if (p.FacingDirection == 3) this.faceRight = false;
        }

        // sorted just behind the farmer, so it never covers them
        float depth = p.StandingPixel.Y / 10000f - 0.0006f;

        foreach (var (s, _, life) in this.sparks)
        {
            Vector2 sl = Game1.GlobalToLocal(Game1.viewport, s);
            int size = life > 14 ? 6 : 4;
            b.Draw(Game1.staminaRect, new Rectangle((int)sl.X, (int)sl.Y, size, size), null,
                (life % 2 == 0 ? new Color(236, 232, 250) : new Color(176, 168, 204)) * (life / 26f * 0.85f * this.alpha),
                0f, Vector2.Zero, SpriteEffects.None, depth - 0.0002f);
        }

        float ground = p.Position.Y + 72;
        float height = Math.Max(0f, ground - at.Y);
        float shadowScale = MathHelper.Clamp(3.0f - height / 90f, 1.0f, 3.0f);
        Vector2 sh = Game1.GlobalToLocal(Game1.viewport, new Vector2(at.X, ground));
        b.Draw(Game1.shadowTexture, sh, null, Color.White * (0.5f * this.alpha), 0f,
            new Vector2(Game1.shadowTexture.Bounds.Center.X, Game1.shadowTexture.Bounds.Center.Y), shadowScale, SpriteEffects.None, depth - 0.0004f);

        Vector2 local = Game1.GlobalToLocal(Game1.viewport, at);
        b.Draw(this.sheet, local, new Rectangle(frame * GhostArt.Frame, row * GhostArt.Frame, GhostArt.Frame, GhostArt.Frame),
            tint * this.alpha, tilt, new Vector2(GhostArt.Frame / 2f, GhostArt.Frame / 2f), Scale,
            this.faceRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally, depth);
    }
}
