using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Companions;
using StardewValley.Locations;
using StardewValley.Mobile;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.Pathfinding;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using xTile.Dimensions;
using SObject = StardewValley.Object;

namespace AutoMiner;

internal enum Kind { Ore, Gem, Boulder, Stone, Rock, Crate, Supply, Loot, Twig, Forage, Weeds, Tree, Wood, Crop, Refill }

/// <summary>One thing on the floor: an object, or a boulder which covers several tiles.</summary>
internal record Thing(Kind Kind, Point Tile, ResourceClump? Clump, Point[] Footprint);

/// <summary>One thing to do: stand at <see cref="Stand"/>, face <see cref="Tile"/>, and break it, pick it up, or climb it.</summary>
internal class Job
{
    public Kind Kind;
    public Point Tile;              // the tile to hit
    public Point Stand;             // the tile to hit it from
    public Stack<Point>? Path;      // steps to Stand; null or empty = already there
    public ResourceClump? Clump;
    public bool Ladder;
    public int Swings;
    public int NoProgress;
    public int NoStart;
    public int Replans;
    public int TapTries;
    public float Hp;
    public string Label = "";
}

/// <summary>
/// The autopilot. Priority, from the top, on every tick:
///   1. Safety stops (very late, backpack full, no energy, the player touched the screen).
///   2. Eat, if health or energy is low.
///   3. Fight a monster which is close.
///   4. The job in hand (walk, then swing).
///   5. A new job: the cheapest reachable wanted thing, by walking distance plus a small bias (ore, then gems, crates,
///      boulders, stone). If nothing wanted can be reached, break the first obstacle on the cheapest route to one.
///   6. If nothing is left and "Go down" is on, the ladder.
/// It uses the game's own pieces: PathFindController (the walker which Farmer.Update drives), MeleeWeapon.leftClick (a sword
/// swing), Farmer.BeginUsingTool with lastClick (a pickaxe or axe swing), Farmer.eatObject (what the Auto Eat mod calls) and
/// GameLocation.checkAction (a tap on a ladder or forage).
/// </summary>
internal class Miner
{
    private const int MaxSwings = 40;
    private const int MaxReplans = 8;
    private const int PathLimit = 4000;
    private const int Engage = 64 * 3;      // a monster this close (pixels) is fought
    private const int Reach = 100;          // a monster this close is hit
    private const int WaitForFlyer = 240;   // 4 seconds of standing still for a flying monster, then back to work
    private const int GiveUpFight = 1500;   // 25 seconds on one monster, then ignore it

    private static readonly HashSet<string> OreIds = new() { "751", "290", "764", "765", "95" };
    // the game's breakStone always gives (O)390 Stone for these ids; every other plain rock drops by chance
    private static readonly HashSet<string> StoneIds = new() { "668", "670", "845", "846", "847" };
    private static readonly HashSet<string> GemIds = new() { "2", "4", "6", "8", "10", "12", "14", "44", "46", "75", "76", "77", "819", "843", "844" };

    private readonly Func<ModConfig> config;
    private readonly Action<string> say;
    private readonly Action<string> log;

    private Job? job;
    private bool swinging, sawUsing, holding, fighting, mineMode;
    private int cooldown, stuck, now, noEat, frozen, swingTick, fightAttempt;
    private bool fightPending;
    private Vector2 lastPos;
    private string? lastLocation;
    private int previousTool = -1;
    private readonly HashSet<Point> skip = new();
    private readonly Dictionary<Monster, int> fightTicks = new();
    private readonly Dictionary<Monster, int> ignoreUntil = new();
    private int fallWait, collectUntil;
    private bool hunting;   // true once the mining is done: monsters are fought from any distance
    private string hint = "";
    private readonly Dictionary<Point, bool> freeMemo = new();   // walkable tiles, for one planning round
    private readonly Dictionary<Monster, int> waited = new();
    private int lastRepath;

    public bool Running { get; private set; }

    /// <summary>What the pill on screen says.</summary>
    public string Status { get; private set; } = "";

    public Miner(Func<ModConfig> config, Action<string> say, Action<string> log)
    {
        this.config = config;
        this.say = say;
        this.log = log;
    }

    private ModConfig Cfg => this.config();

    // ---- start and stop -------------------------------------------------------------------------------------------

    public void Start()
    {
        if (Game1.currentLocation == null || (this.ToolSlot<Pickaxe>() < 0 && this.ToolSlot<Axe>() < 0 && this.ToolSlot<WateringCan>() < 0))
        {
            this.say("Put a pickaxe, axe or watering can in your backpack first.");
            return;
        }
        this.mineMode = Game1.currentLocation is MineShaft;
        this.Reset();
        this.previousTool = Game1.player.CurrentToolIndex;
        this.Running = true;
        this.Status = "Starting";
        this.AddFairy();
    }

    // The game's own Fairy Box trinket makes its fairy exactly like this: a FlyingCompanion added to the farmer's companions.
    // The game moves it, draws it and lights it itself, and it follows through warps.
    private FlyingCompanion? fairy;

    private void AddFairy()
    {
        try
        {
            if (!this.Cfg.Fairy || this.fairy != null)
                return;
            this.fairy = new FlyingCompanion(0, -1);
            Game1.player.AddCompanion(this.fairy);
        }
        catch (Exception ex)
        {
            this.fairy = null;
            this.log("Fairy failed: " + ex.Message);
        }
    }

    private void RemoveFairy()
    {
        if (this.fairy == null)
            return;
        try
        {
            Game1.player.RemoveCompanion(this.fairy);
        }
        catch
        {
            // the farmer may be mid-warp; the game drops companions with the farmer
        }
        this.fairy = null;
    }

    public void Stop(string? why = null)
    {
        if (!this.Running)
            return;
        this.Running = false;
        this.Status = "";
        this.Reset();
        this.RemoveFairy();
        try
        {
            this.StopWalking(Game1.player);
            Game1.player.Halt();
            if (this.previousTool >= 0 && this.previousTool < Game1.player.Items.Count)
                Game1.player.CurrentToolIndex = this.previousTool;
        }
        catch
        {
            // the farmer may be mid-warp; nothing to undo then
        }
        this.previousTool = -1;
        if (why != null)
            this.say(why);
    }

    private void Reset()
    {
        this.job = null;
        this.swinging = this.sawUsing = this.holding = this.fighting = false;
        this.cooldown = this.stuck = this.noEat = this.lastRepath = 0;
        this.skip.Clear();
        this.hunting = false;
        this.fightTicks.Clear();
        this.ignoreUntil.Clear();
        this.waited.Clear();
        this.lastLocation = null;
    }

    public void OnWarped()
    {
        if (this.Running && !this.mineMode)
            this.Stop("You left the area.");
        else
        {
            // a level change in the middle of a walk or a swing can leave the farmer in a half state (frozen sprite, no walk
            // animation, still "using a tool"); clear it, and wait a moment for the new level to settle
            this.Reset();
            this.Settle(Game1.player);
            this.cooldown = 45;
        }
    }

    // ---- walking: the game's own tap-to-move ------------------------------------------------------------------------

    private TapToMove? Tap => Game1.currentLocation?.tapToMove;

    private bool TapBusy => this.Tap?.Moving == true;

    /// <summary>Walks to a tile the way a tap does: the game finds the path and drives the farmer as if the joystick were held, so the
    /// walk animation, speed and collisions are the game's own. Returns false if the game did not start a walk.</summary>
    private bool TapTo(Point tile)
    {
        TapToMove? tap = this.Tap;
        if (tap == null)
            return false;
        try
        {
            // The game's tap to move ends a walk by using the tool in the hand on the tile tapped (TapToMove.OnReachEndOfPath sets
            // "use tool"). With an axe, pickaxe, hoe or sword in hand that swings on arrival and breaks paths and flooring or tills
            // the ground. So walk empty handed; the right tool is picked again just before every swing.
            if (Game1.player.CurrentToolIndex >= 0 && Game1.player.CurrentTool != null)
                Game1.player.CurrentToolIndex = -1;
            int vx = Game1.viewport.X, vy = Game1.viewport.Y;
            int mx = tile.X * 64 + 32 - vx, my = tile.Y * 64 + 32 - vy;
            tap.Reset(true);
            tap.OnTap(mx, my, vx, vy, 0);
            tap.OnTapRelease(mx, my, vx, vy);
            return tap.Moving;
        }
        catch (Exception ex)
        {
            this.log("Tap to move failed: " + ex.Message);
            return false;
        }
    }

    // Our own walker for when tap-to-move is unavailable. The farmer's walk animation is driven by Farmer.movementDirections
    // (Farmer.updateMovementAnimation overwrites the Character move flags from it), and only Farmer.setMoving fills it.
    // PathFindController only sets the Character flags, which is why it slid without animation. So we steer with setMoving.
    private Stack<Point>? walkPath;
    private Point walkEnd;

    private void SteerStop(Farmer player)
    {
        foreach (byte code in new byte[] { 1, 2, 4, 8 })
            if (player.movementDirections.Contains(code))
                player.setMoving((byte)(code + 32));
    }

    private void StartWalk(Farmer player, Stack<Point> path, Point end)
    {
        this.walkPath = path;
        this.walkEnd = end;
    }

    /// <summary>One step of our own walk. Returns true while still walking.</summary>
    private bool WalkStep(Farmer player)
    {
        if (this.walkPath == null)
            return false;
        Point here = player.StandingPixel;
        while (this.walkPath.Count > 0)
        {
            Point n = this.walkPath.Peek();
            int ddx = n.X * 64 + 32 - here.X, ddy = n.Y * 64 + 32 - here.Y;
            if (Math.Abs(ddx) <= 6 && Math.Abs(ddy) <= 6)
                this.walkPath.Pop();
            else
                break;
        }
        if (this.walkPath.Count == 0)
        {
            this.walkPath = null;
            this.SteerStop(player);
            player.Halt();
            return false;
        }
        Point next = this.walkPath.Peek();
        int dx = next.X * 64 + 32 - here.X, dy = next.Y * 64 + 32 - here.Y;
        byte want = Math.Abs(dx) > Math.Abs(dy) ? (byte)(dx > 0 ? 2 : 8) : (byte)(dy > 0 ? 4 : 1);
        foreach (byte code in new byte[] { 1, 2, 4, 8 })
            if (code != want && player.movementDirections.Contains(code))
                player.setMoving((byte)(code + 32));
        if (!player.movementDirections.Contains(want))
            player.setMoving(want);
        return true;
    }

    private void StopWalking(Farmer player)
    {
        if (this.walkPath != null)
        {
            this.walkPath = null;
            try
            {
                this.SteerStop(player);
            }
            catch
            {
                // nothing to stop
            }
        }
        player.controller = null;
        try
        {
            this.Tap?.Reset(true);
        }
        catch
        {
            // nothing to stop
        }
    }

    private void Settle(Farmer player)
    {
        try
        {
            this.StopWalking(player);
            player.completelyStopAnimatingOrDoingAction();
            player.forceCanMove();
        }
        catch
        {
            // the farmer is mid-warp; the next tick tries again
        }
    }

    // ---- every tick -----------------------------------------------------------------------------------------------

    public void Tick()
    {
        if (!this.Running)
            return;
        this.now++;

        Farmer player = Game1.player;
        if (!StardewModdingAPI.Context.IsWorldReady)
            return;
        GameLocation? here = Game1.currentLocation;
        if (here == null || (this.mineMode && here is not MineShaft))
        {
            this.Stop("You left the mine.");
            return;
        }
        GameLocation mine = here;

        // a fall down a shaft is a warp of its own
        if (here is MineShaft shaftHere && shaftHere.isFallingDownShaft)
            return;

        // wait out menus, cutscenes, fades and warps
        if (Game1.activeClickableMenu != null || Game1.eventUp || Game1.dialogueUp || Game1.isWarping || Game1.fadeToBlack || Game1.globalFade || Game1.currentMinigame != null)
            return;

        // a touch on the joystick or a button means the player wants control back
        if (Game1.virtualJoypad?.TouchingJoystickOrButton == true)
        {
            this.Stop("You took control.");
            return;
        }

        string key = mine.NameOrUniqueName ?? "";
        if (this.lastLocation != key)
        {
            this.Reset();
            this.lastLocation = key;
        }

        // 1. safety
        if (this.Cfg.StopAtTime && Game1.timeOfDay >= this.Cfg.StopTime)
        {
            this.Stop("It is late.");
            return;
        }
        if (player.freeSpotsInInventory() <= 0)
        {
            this.Stop("Your backpack is full.");
            return;
        }

        // a swing or a meal in progress
        if (player.isEating || player.UsingTool)
        {
            if (player.UsingTool && this.fightPending)
            {
                this.fightPending = false;   // the swing started
                this.fightAttempt = 0;
            }
            if (!this.fighting)
            {
                this.sawUsing |= player.UsingTool;
                this.swinging |= player.UsingTool;
            }
            return;
        }
        this.fighting = false;

        // give a swing a few ticks to start before judging it (some start on the game's next update)
        if ((this.swinging && !this.sawUsing || this.fightPending) && this.now - this.swingTick < 4)
            return;
        if (this.fightPending)
        {
            this.fightPending = false;
            this.fightAttempt++;   // it did not start; the next swing tries another way
        }
        if (this.swinging)
        {
            this.swinging = false;
            this.AfterSwing(mine);
        }
        if (player.freezePause > 0)
            return;

        // not moving, not swinging, not eating, yet the game says the farmer cannot move: that is the frozen sprite. Free it.
        if (!player.CanMove && !player.UsingTool && !player.isEating && !player.FarmerSprite.PauseForSingleAnimation)
        {
            if (++this.frozen > 20)
            {
                this.frozen = 0;
                this.Settle(player);
            }
            return;
        }
        this.frozen = 0;

        // 2. eat
        if (this.Cfg.EatWhenLow && this.NeedsFood())
        {
            if (this.now >= this.noEat)
            {
                if (this.TryEat(player))
                {
                    this.Status = "Eating";
                    return;
                }
                this.noEat = this.now + 120;   // nothing to eat just now; look again in two seconds
                if (!this.HasFood())
                {
                    this.Stop("Low on health or energy and no food.");
                    return;
                }
            }
        }
        if (player.Stamina < (this.Cfg.EatWhenLow ? 1f : 4f))
        {
            this.Stop("Out of energy.");
            return;
        }

        // 3. monsters
        if (this.Fight(mine, player))
            return;

        // walking: just watch that we are not stuck
        if (this.walkPath != null)
            this.WalkStep(player);
        if (player.controller != null || this.TapBusy || this.walkPath != null)
        {
            this.stuck = Vector2.DistanceSquared(player.Position, this.lastPos) < 0.25f ? this.stuck + 1 : 0;
            this.lastPos = player.Position;
            if (this.stuck > 120)
            {
                this.GiveUpJob();
                this.StopWalking(player);
            }
            return;
        }
        this.stuck = 0;
        if (this.job != null || !TreeFalling(mine))
            this.fallWait = 0;

        if (this.cooldown > 0)
        {
            this.cooldown--;
            return;
        }
        if (this.job == null && this.now < this.collectUntil)
        {
            this.Status = "Collecting";
            return;
        }

        // 4 and 5. the job in hand, or a new one
        if (this.job == null)
        {
            this.job = this.Plan(mine, late: false);
            if (this.job != null)
                this.hunting = false;
            else if (this.Cfg.HuntMonsters && this.Cfg.FightMonsters && this.Weapon() != null && this.PickTarget(mine, player, true) != null)
            {
                // everything asked for is done: now go after the monsters (Fight does the chasing and hitting while this is on)
                this.hunting = true;
                this.Status = "Hunting monsters";
                return;
            }
            else
            {
                this.hunting = false;
                this.job = this.Plan(mine, late: true);
            }
            if (this.job == null)
            {
                // a felled tree turns into a stump and drops its wood (about 4 tiles to the side) only when it has finished falling.
                // Other work goes first; only when there is none is it worth waiting for.
                if (TreeFalling(mine) && ++this.fallWait < 600)
                {
                    this.Status = "Waiting for the tree to fall";
                    return;
                }
                this.cooldown = 30;
                this.Stop(this.Cfg.GoDown ? "Nothing left to do and no way down." : "Nothing left to do here." + this.hint + "");
                return;
            }
        }

        this.Work(mine);
    }

    // ---- work on the current job -----------------------------------------------------------------------------------

    private void Work(GameLocation mine)
    {
        Job j = this.job!;
        Farmer player = Game1.player;
        this.Status = j.Label;

        if (player.TilePoint != j.Stand)
        {
            // walk the way a tap does; if the game will not start a walk (a joystick-only control setting), use our own path
            if (j.TapTries < 3)
            {
                j.TapTries++;
                if (this.TapTo(j.Stand))
                {
                    this.lastPos = player.Position;
                    return;
                }
            }
            if (j.Path == null || j.Path.Count == 0)
            {
                Stack<Point>? path = this.FindPath(mine, player.TilePoint, j.Stand);
                if (path == null || ++j.Replans > MaxReplans)
                {
                    this.GiveUpJob();
                    return;
                }
                j.Path = path;
            }
            this.StartWalk(player, j.Path, j.Stand);
            j.Path = null;
            this.lastPos = player.Position;
            return;
        }

        int dir = DirectionTo(j.Stand, j.Tile);
        if (j.Ladder)
        {
            player.faceDirection(dir);
            if (IsShaft(mine, j.Tile))
                mine.answerDialogueAction("Shaft_Jump", Array.Empty<string>());   // the shaft asks "jump in?": this is the game's yes
            else
                mine.checkAction(new Location(j.Tile.X, j.Tile.Y), Game1.viewport, player);
            this.job = null;   // a new level follows (a warp), or the question dialogue is open
            this.cooldown = 60;
            return;
        }
        if (j.Kind == Kind.Forage)
        {
            player.faceDirection(dir);
            mine.checkAction(new Location(j.Tile.X, j.Tile.Y), Game1.viewport, player);
            this.skip.Add(j.Tile);   // if it is still there next time (full backpack...), leave it
            this.job = null;
            return;
        }

        if (!this.StillThere(mine, j))
        {
            this.job = null;
            return;
        }
        if (j.Swings >= MaxSwings || j.NoStart > 6 || j.NoProgress >= 3)
        {
            this.GiveUpJob();
            return;
        }

        if (j.Kind == Kind.Loot)
        {
            // standing next to it: the game pulls it in by itself. Wait a moment; if it is still there, leave it.
            if (++j.NoStart > 60)
            {
                this.skip.Add(j.Tile);
                this.job = null;
            }
            return;
        }

        Item? tool = this.ToolFor(j.Kind);
        if (tool == null)
        {
            this.GiveUpJob();
            return;
        }
        player.CurrentToolIndex = player.Items.IndexOf(tool);
        player.faceDirection(dir);
        j.Hp = Hp(mine, j);
        this.Swing(player, tool, new Vector2(j.Tile.X * 64 + 32, j.Tile.Y * 64 + 32), j.NoStart);
        j.Swings++;
        this.swinging = true;
        this.sawUsing = false;
    }

    /// <summary>A pickaxe, axe or watering can start with BeginUsingTool. A sword is not a tool in that sense: the game starts it
    /// with leftClick (the game's own FireTool does this too). Which of these starts it on a phone is not known for sure, so on
    /// each failed start the next way is tried, and the one that works is written to the SMAPI log.</summary>
    private void Swing(Farmer player, Item tool, Vector2 at, int attempt)
    {
        player.lastClick = at;
        this.swingTick = this.now;
        if (tool is MeleeWeapon weapon)
        {
            int way = attempt % 3;
            this.log($"Swing {weapon.Name}: way {way} ({new[] { "leftClick", "FireTool", "BeginUsingTool" }[way]})");
            switch (way)
            {
                case 0: weapon.leftClick(player); break;
                case 1: player.FireTool(); break;
                default: player.BeginUsingTool(); break;
            }
        }
        else
            player.BeginUsingTool();
    }

    private void AfterSwing(GameLocation mine)
    {
        Job? j = this.job;
        if (j == null)
            return;
        if (!this.StillThere(mine, j))
        {
            // it broke. What it dropped starts flying into the backpack by itself after 600 ms (the game's own timer, 36 ticks), so
            // stand still for the number of ticks set in the debug option (60 = one second). A felled tree is different: it
            // keeps falling, so go on at once.
            if (j.Kind != Kind.Tree)
                this.collectUntil = this.now + Math.Max(0, this.Cfg.WaitTicks);
            this.job = null;
            return;
        }
        if (!this.sawUsing)
        {
            j.NoStart++;   // the swing never started
            j.Swings--;
            return;
        }
        if (j.Hp < 0 || Hp(mine, j) < j.Hp)
            j.NoProgress = 0;
        else
            j.NoProgress++;   // the tool is too weak for it, or it is not being hit
    }

    private void GiveUpJob()
    {
        if (this.job != null)
            this.skip.Add(this.job.Tile);
        this.job = null;
    }

    private static bool TreeFalling(GameLocation mine)
    {
        foreach (var pair in mine.terrainFeatures.Pairs)
            if (pair.Value is Tree t && t.falling.Value)
                return true;
        return false;
    }

    /// <summary>Items lying on the ground (wood from a felled tree, drops of monsters and so on): their tile, if the chunk is on the map.</summary>
    private static IEnumerable<Point> LootTiles(GameLocation mine, Func<Vector2, bool>? only = null)
    {
        foreach (Debris d in mine.debris)
        {
            if (d.item == null && string.IsNullOrEmpty(d.itemId.Value))
                continue;
            if (d.Chunks.Count == 0)
                continue;
            Vector2 p = d.Chunks[0].position.Value;
            if (only != null && !only(p))
                continue;
            yield return new Point((int)(p.X / 64), (int)(p.Y / 64));
        }
    }

    /// <summary>The game's own test (Debris.playerInRange): an item within the farmer's magnetic radius (128 pixels, more with a
    /// magnet ring) in both directions is pulled in by itself.</summary>
    private static bool InReach(Vector2 chunk)
    {
        Farmer f = Game1.player;
        Point at = f.StandingPixel;
        int r = f.GetAppliedMagneticRadius() - 8;
        return Math.Abs(chunk.X + 32 - at.X) <= r && Math.Abs(chunk.Y + 32 - at.Y) <= r;
    }

    private bool StillThere(GameLocation mine, Job j)
    {
        if (j.Kind == Kind.Loot)
            return LootTiles(mine).Any(t => Math.Abs(t.X - j.Tile.X) <= 1 && Math.Abs(t.Y - j.Tile.Y) <= 1);
        if (j.Clump != null)
            return mine.resourceClumps.Contains(j.Clump);
        Vector2 at = new(j.Tile.X, j.Tile.Y);
        switch (j.Kind)
        {
            case Kind.Tree:
                return mine.terrainFeatures.TryGetValue(at, out var t1) && t1 is Tree a && !a.stump.Value && !a.falling.Value && a.health.Value > -99;
            case Kind.Wood:
                return mine.terrainFeatures.TryGetValue(at, out var t2) && t2 is Tree b && b.stump.Value && b.health.Value > -99;
            case Kind.Crop:
                return (mine.terrainFeatures.TryGetValue(at, out var t3) && t3 is HoeDirt hd && NeedsWater(hd))
                    || (mine.Objects.TryGetValue(at, out SObject? po) && po is IndoorPot pot && pot.hoeDirt.Value is HoeDirt pd && NeedsWater(pd));
            case Kind.Refill:
                return this.ToolOf<WateringCan>() is WateringCan can && !can.IsBottomless && can.WaterLeft <= 0;
        }
        return mine.Objects.TryGetValue(new Vector2(j.Tile.X, j.Tile.Y), out SObject? o) && o != null && Classify(o) == j.Kind;
    }

    /// <summary>How much is left to break. It must go down with each hit, or the tool cannot break it.</summary>
    private static float Hp(GameLocation mine, Job j)
    {
        if (j.Clump != null)
            return j.Clump.health.Value;
        Vector2 at = new(j.Tile.X, j.Tile.Y);
        if (j.Kind is Kind.Tree or Kind.Wood)
            return mine.terrainFeatures.TryGetValue(at, out var tf) && tf is Tree tr ? tr.health.Value : 0;
        if (j.Kind == Kind.Crop)
            return 1;   // dry; after the can it is gone, which counts as progress
        if (j.Kind == Kind.Refill)
            return -1;
        if (mine.Objects.TryGetValue(new Vector2(j.Tile.X, j.Tile.Y), out SObject? o) && o != null)
            return o is BreakableContainer bc ? CrateHealth(bc) : o.MinutesUntilReady;
        return 0;
    }

    private static readonly System.Reflection.FieldInfo? CrateHealthField =
        typeof(BreakableContainer).GetField("health", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

    /// <summary>The crate's health is protected in the game, so it is read through reflection. -1 if that fails (no progress check).</summary>
    private static float CrateHealth(BreakableContainer bc) =>
        CrateHealthField?.GetValue(bc) is Netcode.NetInt n ? n.Value : -1;

    // ---- fighting --------------------------------------------------------------------------------------------------

    /// <summary>The nearest monster worth fighting: within a few tiles, or anywhere on the floor when hunting. When hunting, ones
    /// being left alone for now (a flyer that would not come, one walled in by rocks) are skipped so the next one is tried.</summary>
    private Monster? PickTarget(GameLocation mine, Farmer player, bool anywhere)
    {
        Monster? target = null;
        float best = float.MaxValue;
        Vector2 me = player.GetBoundingBox().Center.ToVector2();
        foreach (NPC npc in mine.characters)
        {
            if (npc is not Monster m || m.IsInvisible || m.Health <= 0)
                continue;
            float d = Vector2.Distance(m.GetBoundingBox().Center.ToVector2(), me);
            if ((!anywhere && d > Engage) || d >= best)
                continue;
            if (anywhere && this.ignoreUntil.TryGetValue(m, out int until) && this.now < until)
                continue;
            if (m is RockCrab crab && crab.isHidingInShell && this.ToolSlot<Pickaxe>() < 0)
                continue;
            if (this.Avoid(mine, m))
                continue;
            target = m;
            best = d;
        }
        return target;
    }

    /// <summary>Two kinds are not worth fighting: mummies (they get back up a few seconds after they fall unless a bomb finishes
    /// them) and armored bugs (the game's armor shrugs off normal hits). They are left alone: the farmer walks on with its work.</summary>
    private bool Avoid(GameLocation mine, Monster m) =>
        this.Cfg.AvoidTough && (m is Mummy || (m is Bug bug && bug.isArmoredBug.Value));

    private bool Fight(GameLocation mine, Farmer player)
    {
        Monster? target = this.PickTarget(mine, player, this.hunting);
        Vector2 me = player.GetBoundingBox().Center.ToVector2();
        float best = target == null ? float.MaxValue : Vector2.Distance(target.GetBoundingBox().Center.ToVector2(), me);
        if (target == null)
        {
            this.holding = false;
            return false;
        }

        // too long on one monster, or a flyer which will not come: carry on mining, and swing only when it is right here
        this.fightTicks.TryGetValue(target, out int spent);
        this.fightTicks[target] = ++spent;
        bool ignored = this.ignoreUntil.TryGetValue(target, out int until) && this.now < until;
        if (spent > GiveUpFight)
            this.ignoreUntil[target] = this.now + 900;

        Item? weapon = this.Weapon();
        bool crabInShell = target is RockCrab c && c.isHidingInShell;
        Item? tool = crabInShell ? this.ToolOf<Pickaxe>() : weapon;

        if (!this.Cfg.FightMonsters || tool == null)
        {
            // pause: stand still and let the player deal with it
            if (ignored)
                return false;
            this.StandStill(player);
            this.Status = "Paused: monster nearby";
            int paused = this.waited.GetValueOrDefault(target) + 1;
            this.waited[target] = paused;
            if (paused > 600)
            {
                this.ignoreUntil[target] = this.now + 900;
                this.waited.Remove(target);
            }
            return true;
        }

        Vector2 at = target.GetBoundingBox().Center.ToVector2();
        if (best <= Reach && spent <= GiveUpFight)
        {
            // hit it
            this.StandStill(player);
            player.CurrentToolIndex = player.Items.IndexOf(tool);
            player.faceDirection(FaceTo(me, at));
            this.Status = "Fighting " + target.Name;
            this.Swing(player, tool, at, this.fightAttempt);
            this.fighting = true;
            this.fightPending = true;
            return true;
        }
        if (ignored || spent > GiveUpFight)
            return false;

        // not close enough yet
        bool flyer = target.isGlider.Value;
        if (!flyer)
        {
            // walled in by rocks: no way to it, so leave it and keep breaking stones
            if (spent % 30 == 1 && this.FindPath(mine, player.TilePoint, new Point((int)(at.X / 64), (int)(at.Y / 64)), 60) == null)
            {
                this.ignoreUntil[target] = this.now + 300;
                return false;
            }
            this.Status = "Fighting " + target.Name;
            if (!this.TapBusy || this.now - this.lastRepath > 20)
            {
                this.lastRepath = this.now;
                if (this.TapTo(new Point((int)(at.X / 64), (int)(at.Y / 64))))
                    return true;
            }
            else
                return true;
        }

        // a flyer (bat, ghost, serpent...) swoops in on its own: hold still, face it, and hit when it is close
        this.StandStill(player);
        player.faceDirection(FaceTo(me, at));
        this.Status = "Waiting for the monster";
        int wait = this.waited.GetValueOrDefault(target) + 1;
        this.waited[target] = wait;
        if (wait > WaitForFlyer)
        {
            this.ignoreUntil[target] = this.now + 600;
            this.waited.Remove(target);
        }
        return true;
    }

    private void StandStill(Farmer player)
    {
        if (this.holding && player.controller == null && !this.TapBusy && this.walkPath == null)
            return;
        this.holding = true;
        this.StopWalking(player);
        player.Halt();
        if (this.job != null)
            this.job.Path = null;
    }

    private static int FaceTo(Vector2 from, Vector2 to)
    {
        Vector2 d = to - from;
        if (Math.Abs(d.X) > Math.Abs(d.Y))
            return d.X > 0 ? 1 : 3;
        return d.Y > 0 ? 2 : 0;
    }

    private Item? Weapon()
    {
        MeleeWeapon? best = null;
        int bestScore = int.MinValue;
        foreach (Item? item in Game1.player.Items)
        {
            if (item is MeleeWeapon w && !w.isScythe())
            {
                int score = w.minDamage.Value + w.maxDamage.Value;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = w;
                }
            }
        }
        return best;
    }

    // ---- choosing what to do ---------------------------------------------------------------------------------------

    private bool Wants(Kind kind, bool ladderKnown) => kind switch
    {
        Kind.Ore => this.Cfg.Ores,
        Kind.Gem => this.Cfg.Gems,
        Kind.Boulder => this.Cfg.Boulders,
        Kind.Stone => this.Cfg.Stone,   // the other rocks are only broken to find the ladder, at the very end
        Kind.Rock => false,
        Kind.Crate or Kind.Supply => this.Cfg.Crates,
        Kind.Forage => this.Cfg.Forage,
        Kind.Loot => true,
        Kind.Tree => this.Cfg.Trees,
        Kind.Wood or Kind.Twig => this.Cfg.Stumps,   // twigs are the loose branches (and the logs) lying around
        Kind.Crop or Kind.Refill => true,
        _ => false
    };

    /// <summary>A small push in the order: forage and ore first, then gems, crates, boulders, plain stone.</summary>
    private static int Bias(Kind kind) => kind switch
    {
        Kind.Loot or Kind.Forage or Kind.Ore or Kind.Crop or Kind.Refill => 0,
        Kind.Tree or Kind.Wood => 2,
        Kind.Gem => 1,
        Kind.Crate or Kind.Supply => 3,
        Kind.Boulder => 4,
        _ => 5
    };

    /// <summary>What it costs to break something that stands in the way (in steps of walking).</summary>
    private int Cost(Thing t) => t.Kind switch
    {
        Kind.Weeds or Kind.Twig => 3,
        Kind.Stone or Kind.Rock => 4,
        Kind.Ore or Kind.Gem or Kind.Forage => 5,
        Kind.Tree or Kind.Wood => 12,
        Kind.Crate or Kind.Supply => this.Cfg.Crates ? 6 : 12,   // not the crates the player switched off, unless they block
        _ => 10
    };

    private static Kind? Classify(SObject o)
    {
        if (o is BreakableContainer)
            return Kind.Crate;
        if (o.Name.Contains("SupplyCrate"))
            return Kind.Supply;
        if (o.IsTwig())
            return Kind.Twig;
        if (o.IsWeeds())
            return Kind.Weeds;
        if (o.IsBreakableStone())
        {
            if (OreIds.Contains(o.ItemId))
                return Kind.Ore;
            if (GemIds.Contains(o.ItemId))
                return Kind.Gem;
            return StoneIds.Contains(o.ItemId) ? Kind.Stone : Kind.Rock;
        }
        // everything lying about to be picked up: forage, mushrooms, and in the mines quartz, earth crystals, frozen tears, fire
        // quartz, dinosaur eggs and so on (MineShaft.getRandomItemForThisLevel marks all of them as spawned objects; the crystals
        // are minerals, not forage, so isForage() alone would have skipped them)
        if (o.IsSpawnedObject)
            return Kind.Forage;
        return null;
    }

    /// <summary>Early: everything the settings ask for. Late (nothing of that is left, monsters hunted if asked): the shaft or ladder, and
    /// only if there is none, every stone and rock, to find one.</summary>
    private Job? Plan(GameLocation mine, bool late)
    {
        this.freeMemo.Clear();
        Farmer player = Game1.player;
        Point me = player.TilePoint;
        int w = mine.Map.DisplayWidth / 64, h = mine.Map.DisplayHeight / 64;
        List<Point> ladders = mine is MineShaft ? this.Ladders(mine, w, h).ToList() : new List<Point>();
        bool ladderKnown = ladders.Count > 0;
        bool haveAxe = this.ToolSlot<Axe>() >= 0;
        int pick = this.ToolOf<Pickaxe>() is Pickaxe pa ? pa.UpgradeLevel : 0;

        // everything on the floor, whole floor: no radius
        var things = new Dictionary<Point, Thing>();
        foreach (var pair in mine.Objects.Pairs)
        {
            Point tile = new((int)pair.Key.X, (int)pair.Key.Y);
            if (this.skip.Contains(tile) || pair.Value == null)
                continue;
            Kind? kind = Classify(pair.Value);
            if (kind == null || (kind is Kind.Twig && !haveAxe))
                continue;
            things[tile] = new Thing(kind.Value, tile, null, new[] { tile });
        }
        foreach (ResourceClump clump in mine.resourceClumps)
        {
            if (clump is GiantCrop)
                continue;   // giant crops are not rocks
            Point tile = new((int)clump.Tile.X, (int)clump.Tile.Y);
            int id = clump.parentSheetIndex.Value;
            Kind ck;
            if (id is 600 or 602)   // large stump, hollow log: axe
            {
                if (!this.Cfg.Stumps || !haveAxe)
                    continue;
                ck = Kind.Wood;
            }
            else if (id is 148 or 622 or 672 or 752 or 754 or 756 or 758 && !((id == 622 && pick < 3) || (id == 672 && pick < 2)))
                ck = Kind.Boulder;   // the big meteorite and boulder need a stronger pickaxe
            else
                continue;
            if (this.skip.Contains(tile))
                continue;
            var foot = new List<Point>();
            for (int x = 0; x < clump.width.Value; x++)
                for (int y = 0; y < clump.height.Value; y++)
                    foot.Add(new Point(tile.X + x, tile.Y + y));
            var thing = new Thing(ck, tile, clump, foot.ToArray());
            foreach (Point f in foot)
                things[f] = thing;
        }

        // trees: grown ones (not tapped, not mystic) and stumps. Young trees, fruit trees and the Town's trees are left alone.
        this.hint = "";
        int treesSeen = 0, stumpsSeen = 0;
        foreach (var pair in mine.terrainFeatures.Pairs)
        {
            if (pair.Value is Tree seen && seen.health.Value > -99 && !seen.falling.Value)
            {
                if (seen.stump.Value) stumpsSeen++;
                else if (seen.growthStage.Value >= 5 && seen.treeType.Value != "8") treesSeen++;
            }
        }
        if (!haveAxe && (treesSeen > 0 || stumpsSeen > 0))
            this.hint = " There are trees here but no axe in your toolbar.";
        else if (!this.Cfg.Trees && treesSeen > 0)
            this.hint = $" {treesSeen} trees here: turn on Chop trees.";
        else if (mine is Town && treesSeen > 0)
            this.hint = " Trees in town are left alone.";
        this.log($"Plan: {treesSeen} grown trees, {stumpsSeen} stumps; Chop trees {(this.Cfg.Trees ? "on" : "off")}, Stumps {(this.Cfg.Stumps ? "on" : "off")}, axe {(haveAxe ? "yes" : "no")}");
        if ((this.Cfg.Trees || this.Cfg.Stumps) && haveAxe && mine is not Town)
        {
            foreach (var pair in mine.terrainFeatures.Pairs)
            {
                if (pair.Value is not Tree tree || tree.health.Value <= -99 || tree.falling.Value)
                    continue;
                Point tile = new((int)pair.Key.X, (int)pair.Key.Y);
                if (this.skip.Contains(tile) || mine.Objects.ContainsKey(pair.Key))   // an object on a tree's tile is a tapper
                    continue;
                if (tree.stump.Value)
                {
                    if (this.Cfg.Stumps)
                        things[tile] = new Thing(Kind.Wood, tile, null, new[] { tile });
                }
                else if (this.Cfg.Trees && tree.growthStage.Value >= 5 && !tree.tapped.Value && tree.treeType.Value != "8")
                    things[tile] = new Thing(Kind.Tree, tile, null, new[] { tile });
            }
        }

        // crops which are dry; with an empty can, the water to refill it
        var extra = new List<Thing>();
        foreach (Point lt in LootTiles(mine, p => !InReach(p)).Distinct())
            if (!this.skip.Contains(lt) && InMap(lt, w, h))
                extra.Add(new Thing(Kind.Loot, lt, null, new[] { lt }));
        if (this.Cfg.Water && this.ToolOf<WateringCan>() is WateringCan can)
        {
            var dry = new List<Point>();
            foreach (var pair in mine.terrainFeatures.Pairs)
            {
                if (pair.Value is HoeDirt hd && NeedsWater(hd))
                    dry.Add(new Point((int)pair.Key.X, (int)pair.Key.Y));
            }
            foreach (var pair in mine.Objects.Pairs)
            {
                if (pair.Value is IndoorPot pot && pot.hoeDirt.Value is HoeDirt pd && NeedsWater(pd))
                    dry.Add(new Point((int)pair.Key.X, (int)pair.Key.Y));
            }
            dry.RemoveAll(p => this.skip.Contains(p));
            if (dry.Count > 0 && !can.IsBottomless && can.WaterLeft <= 0)
            {
                for (int x = 0; x < w; x++)
                    for (int y = 0; y < h; y++)
                        if (!this.skip.Contains(new Point(x, y)) && mine.CanRefillWateringCanOnTile(x, y))
                            extra.Add(new Thing(Kind.Refill, new Point(x, y), null, new[] { new Point(x, y) }));
            }
            else
                extra.AddRange(dry.Select(p => new Thing(Kind.Crop, p, null, new[] { p })));
        }

        var wanted = things.Values.Distinct().Where(t => this.Wants(t.Kind, ladderKnown)).Concat(extra).ToList();
        this.log($"Plan ({(late ? "late" : "early")}): {wanted.Count} wanted things on the map");
        if (!late)
        {
            Job? first = wanted.Count == 0 ? null : this.Choose(mine, me, w, h, things, wanted, "", false);
            if (first == null && wanted.Count > 0 && this.hint.Length == 0)
                this.hint = $" Found {wanted.Count} things to do, but there is no way to walk to any of them.";
            return first;
        }
        if (!this.Cfg.GoDown)
            return null;

        var ladderThings = ladders.Where(l => !this.skip.Contains(l)).Select(l => new Thing(Kind.Stone, l, null, new[] { l })).ToList();
        // the shaft is better than the ladder (several floors at once), unless the farmer is too weak for the 3 damage
        var shaftThings = Game1.player.health > 6 ? ladderThings.Where(t => IsShaft(mine, t.Tile)).ToList() : new List<Thing>();
        // no ladder yet: it may sit under a rock, so break them all, nearest first
        var search = ladderKnown ? new List<Thing>() : things.Values.Distinct().Where(t => t.Kind is Kind.Stone or Kind.Rock).ToList();
        foreach (var (goals, label, ladder) in new[] { (shaftThings, "Jumping down the shaft", true), (ladderThings, "Going down", true), (search, "Looking for the ladder", false) })
        {
            if (goals.Count == 0)
                continue;
            Job? j = this.Choose(mine, me, w, h, things, goals, label, ladder);
            if (j != null)
                return j;
        }
        return null;
    }

    /// <summary>Walk the whole floor once (cheapest steps first) and take the cheapest goal. If every goal is walled in by
    /// breakable things, take the first one of those on the cheapest route.</summary>
    private Job? Choose(GameLocation mine, Point me, int w, int h, Dictionary<Point, Thing> things, List<Thing> goals, string label, bool ladder)
    {
        // pass 1: only free tiles
        int[] free = this.Walk(mine, me, w, h, things, false, out _);
        var options = new List<(int Cost, Thing Thing, Point Stand)>();
        foreach (Thing t in goals)
        {
            foreach (Point stand in Around(t))
            {
                if (!InMap(stand, w, h) || free[stand.Y * w + stand.X] == int.MaxValue)
                    continue;
                options.Add((free[stand.Y * w + stand.X] + (ladder ? 0 : Bias(t.Kind)), t, stand));
            }
        }
        int tried = 0;
        foreach (var o in options.OrderBy(o => o.Cost))
        {
            if (++tried > 16)
                break;   // each try is a real path search; a few are enough
            Stack<Point>? path = o.Stand == me ? new Stack<Point>() : this.FindPath(mine, me, o.Stand);
            if (path == null)
                continue;
            Point tile = o.Thing.Footprint.OrderBy(f => Math.Abs(f.X - o.Stand.X) + Math.Abs(f.Y - o.Stand.Y)).First();
            return new Job
            {
                Kind = o.Thing.Kind, Tile = tile, Stand = o.Stand, Path = path, Clump = o.Thing.Clump, Ladder = ladder,
                Label = ladder ? label : Verb(o.Thing.Kind)
            };
        }

        // pass 2: things may be walked through if they are broken first
        int[] cost = this.Walk(mine, me, w, h, things, true, out Point[] parent);
        Thing? bestGoal = null;
        Point bestStand = default;
        int bestCost = int.MaxValue;
        foreach (Thing t in goals)
        {
            foreach (Point stand in Around(t))
            {
                if (!InMap(stand, w, h))
                    continue;
                int c = cost[stand.Y * w + stand.X];
                if (c != int.MaxValue && c + (ladder ? 0 : Bias(t.Kind)) < bestCost)
                {
                    bestCost = c + (ladder ? 0 : Bias(t.Kind));
                    bestGoal = t;
                    bestStand = stand;
                }
            }
        }
        if (bestGoal == null)
            return null;

        // follow the route back from the goal to me and pick the obstacle nearest to me
        var route = new List<Point>();
        for (Point p = bestStand; ; p = parent[p.Y * w + p.X])
        {
            route.Add(p);
            if (p == me)
                break;
            if (route.Count > w * h)
                return null;
        }
        route.Reverse();
        for (int i = 1; i < route.Count; i++)
        {
            if (!things.TryGetValue(route[i], out Thing? block) || block == bestGoal)
                continue;
            Point stand = route[i - 1];
            Stack<Point>? path = stand == me ? new Stack<Point>() : this.FindPath(mine, me, stand);
            if (path == null)
                return null;
            return new Job { Kind = block.Kind, Tile = route[i], Stand = stand, Path = path, Clump = block.Clump, Label = "Clearing the way" };
        }

        // the goal itself is the first thing in the way
        return null;
    }

    private static IEnumerable<Point> Around(Thing t)
    {
        foreach (Point f in t.Footprint)
        {
            foreach (Point d in new[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) })
            {
                Point s = new(f.X + d.X, f.Y + d.Y);
                if (!t.Footprint.Contains(s))
                    yield return s;
            }
        }
    }

    private static bool InMap(Point p, int w, int h) => p.X >= 0 && p.Y >= 0 && p.X < w && p.Y < h;

    /// <summary>Cheapest cost from <paramref name="me"/> to every tile. A free tile costs 1. With <paramref name="breakThrough"/>
    /// a breakable thing can be entered too, at the price of breaking it.</summary>
    private int[] Walk(GameLocation mine, Point me, int w, int h, Dictionary<Point, Thing> things, bool breakThrough, out Point[] parent)
    {
        var cost = new int[w * h];
        parent = new Point[w * h];
        Array.Fill(cost, int.MaxValue);
        var queue = new PriorityQueue<Point, int>();
        cost[me.Y * w + me.X] = 0;
        parent[me.Y * w + me.X] = me;
        queue.Enqueue(me, 0);
        Point[] steps = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };
        var freeCache = this.freeMemo;

        while (queue.TryDequeue(out Point at, out int soFar))
        {
            if (soFar > cost[at.Y * w + at.X])
                continue;
            // a thing is a dead end for a free walk, and when broken through it is entered but not left through a second one
            foreach (Point s in steps)
            {
                Point next = new(at.X + s.X, at.Y + s.Y);
                if (!InMap(next, w, h))
                    continue;
                int step;
                if (things.TryGetValue(next, out Thing? t))
                {
                    if (!breakThrough || this.skip.Contains(next))
                        continue;
                    step = this.Cost(t);
                }
                else
                {
                    if (!freeCache.TryGetValue(next, out bool open))
                        freeCache[next] = open = IsFree(mine, next);
                    if (!open)
                        continue;
                    step = 1;
                }
                int total = soFar + step;
                if (total < cost[next.Y * w + next.X])
                {
                    cost[next.Y * w + next.X] = total;
                    parent[next.Y * w + next.X] = at;
                    queue.Enqueue(next, total);
                }
            }
        }
        return cost;
    }

    /// <summary>Whether the farmer can stand on the tile. This is exactly the question the game's own path finder asks (the same box,
    /// the same collision call), so a tile counted as free here is one the farmer can really walk to. Checking tile flags and
    /// terrain features by hand missed things (outdoors especially) and made whole forests look walled in.</summary>
    private static bool IsFree(GameLocation mine, Point p)
    {
        if (mine.isWaterTile(p.X, p.Y))
            return false;
        try
        {
            return !mine.isCollidingPosition(new Microsoft.Xna.Framework.Rectangle(p.X * 64 + 1, p.Y * 64 + 1, 62, 62), Game1.viewport, true, 0, false, Game1.player, true, false, false, false);
        }
        catch
        {
            return false;
        }
    }

    private Stack<Point>? FindPath(GameLocation mine, Point from, Point to, int limit = PathLimit)
    {
        try
        {
            return PathFindController.findPath(from, to, PathFindController.isAtEndPoint, mine, Game1.player, limit);
        }
        catch
        {
            return null;
        }
    }

    // ---- ladders ---------------------------------------------------------------------------------------------------

    /// <summary>Tile 174 is the shaft: it drops the farmer several floors at once (and costs 3 health).</summary>
    private static bool IsShaft(GameLocation mine, Point tile) => mine.getTileIndexAt(tile, "Buildings", "mine") == 174;

    private IEnumerable<Point> Ladders(GameLocation mine, int width, int height)
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int index = mine.getTileIndexAt(new Point(x, y), "Buildings", "mine");
                if (index is 173 or 174)   // the ladder down and the shaft, the two tiles MineShaft.checkAction sends down
                    yield return new Point(x, y);
            }
        }
    }

    // ---- eating ----------------------------------------------------------------------------------------------------

    private bool NeedsFood()
    {
        Farmer p = Game1.player;
        int pct = this.Cfg.EatAt <= 1 ? 1 : this.Cfg.EatAt <= 5 ? 5 : 25;
        // Energy is eaten back before it reaches 0, because at 0 the farmer is exhausted. A swing can cost a couple of points, so
        // the line is never lower than 3.
        float stamina = Math.Max(3f, p.MaxStamina * pct / 100f);
        return p.health <= Math.Max(1f, p.maxHealth * pct / 100f) || p.Stamina <= stamina;
    }

    private static bool IsFood(Item? item) =>
        item is SObject food && food.Edibility > 0 && food.QualifiedItemId != "(O)434" && food.Category != SObject.artisanGoodsCategory;

    private bool HasFood() => Game1.player.Items.Any(IsFood);

    /// <summary>Eats the way the Auto Eat mod does: Farmer.eatObject on the food itself, no toolbar switching. The cheapest food per
    /// point of edibility goes first, and the stack is reduced only when the farmer really started eating.</summary>
    private bool TryEat(Farmer p)
    {
        SObject? food = p.Items.OfType<SObject>().Where(IsFood)
            .OrderBy(f => (double)f.salePrice() / f.Edibility)
            .FirstOrDefault();
        if (food == null)
            return false;

        this.StopWalking(p);
        this.holding = false;
        if (this.job != null)
            this.job.Path = null;
        int facing = p.FacingDirection;
        int tool = p.CurrentToolIndex;
        p.eatObject(food);
        if (!p.isEating)
        {
            // the game refused (a food or drink already working, say): try again later
            p.CurrentToolIndex = tool;
            return false;
        }
        food.Stack--;
        if (food.Stack <= 0)
            p.removeItemFromInventory(food);
        p.FacingDirection = facing;
        p.CurrentToolIndex = tool;
        return true;
    }

    // ---- small helpers ---------------------------------------------------------------------------------------------

    /// <summary>The right tool for the job. A crate or barrel goes to a sword; a supply crate, stone, weeds and boulders to the
    /// pickaxe; a twig to the axe.</summary>
    private Item? ToolFor(Kind kind) => kind switch
    {
        Kind.Crate => this.Weapon() ?? this.ToolOf<Pickaxe>(),
        Kind.Twig or Kind.Tree or Kind.Wood => this.ToolOf<Axe>(),
        Kind.Crop or Kind.Refill => this.ToolOf<WateringCan>(),
        _ => this.ToolOf<Pickaxe>()
    };

    private T? ToolOf<T>() where T : Tool
    {
        foreach (Item? item in Game1.player.Items)
        {
            if (item is T t)
                return t;
        }
        return null;
    }

    private int ToolSlot<T>() where T : Tool
    {
        IList<Item> items = Game1.player.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] is T)
                return i;
        }
        return -1;
    }

    private static int DirectionTo(Point from, Point to)
    {
        if (to.Y < from.Y) return 0;
        if (to.X > from.X) return 1;
        if (to.Y > from.Y) return 2;
        return 3;
    }

    private static string Verb(Kind kind) => kind switch
    {
        Kind.Tree => "Chopping a tree",
        Kind.Wood => "Chopping a stump",
        Kind.Crop => "Watering crops",
        Kind.Refill => "Refilling the can",
        Kind.Forage => "Picking things up",
        Kind.Loot => "Picking up items",
        _ => "Mining " + Name(kind)
    };

    private static bool NeedsWater(HoeDirt hd) =>
        hd.crop != null && !hd.crop.dead.Value && hd.needsWatering() && !hd.isWatered() && !hd.hasPaddyCrop();

    private static string Name(Kind kind) => kind switch
    {
        Kind.Ore => "ore",
        Kind.Gem => "a gem stone",
        Kind.Boulder => "a boulder",
        Kind.Stone or Kind.Rock => "stone",
        Kind.Crate or Kind.Supply => "a crate",
        Kind.Forage => "forage",
        Kind.Loot => "items",
        Kind.Weeds => "weeds",
        _ => "something"
    };
}
