using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.Pathfinding;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using xTile.Dimensions;
using SObject = StardewValley.Object;

namespace AutoMiner;

internal enum Kind { Ore, Gem, Boulder, Stone, Crate, Twig, Forage, Weeds }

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
    public int Replans;
    public string Label = "";
}

/// <summary>
/// The autopilot. It uses the game's own pieces: PathFindController (the game's walker, which Farmer.Update drives through
/// Character.controller), Farmer.BeginUsingTool with lastClick (what pressUseToolButton ends with), Farmer.eatHeldObject (what
/// the game uses when you eat from the toolbar), and GameLocation.checkAction (what a tap on a ladder or forage does).
/// </summary>
internal class Miner
{
    private const int LateHour = 2500;      // 1 AM: stop before the farmer passes out at 2 AM
    private const int MaxSwings = 14;
    private const int MaxReplans = 8;
    private const int MonsterWait = 600;   // 10 seconds of waiting, then give up
    private const int Look = 5;             // how many of the nearest targets get a path test per plan
    private const int PathLimit = 1200;

    private static readonly HashSet<string> OreIds = new() { "751", "290", "764", "765", "95" };
    private static readonly HashSet<string> GemIds = new() { "2", "4", "6", "8", "10", "12", "14", "44", "46", "75", "76", "77", "819", "843", "844" };

    private readonly Func<ModConfig> config;
    private readonly Action<string> say;

    private Job? job;
    private bool swinging, eating;
    private int cooldown, stuck;
    private Vector2 lastPos;
    private string? lastLocation;
    private int previousTool = -1;
    private readonly HashSet<Point> skip = new();
    private bool noLadderWarned;
    private int monsterWait, eatTries;
    private float eatMark;

    public bool Running { get; private set; }

    /// <summary>What the pill on screen says.</summary>
    public string Status { get; private set; } = "";

    public Miner(Func<ModConfig> config, Action<string> say)
    {
        this.config = config;
        this.say = say;
    }

    private ModConfig Cfg => this.config();

    // ---- start and stop -------------------------------------------------------------------------------------------

    public void Start()
    {
        if (Game1.currentLocation is not MineShaft)
        {
            this.say("Auto Miner works inside the mines.");
            return;
        }
        if (this.ToolSlot<Pickaxe>() < 0)
        {
            this.say("Put a pickaxe in your backpack first.");
            return;
        }
        this.Reset();
        this.previousTool = Game1.player.CurrentToolIndex;
        this.Running = true;
        this.Status = "Starting";
    }

    public void Stop(string? why = null)
    {
        if (!this.Running)
            return;
        this.Running = false;
        this.Status = "";
        this.Reset();
        try
        {
            Game1.player.controller = null;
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
        this.swinging = this.eating = false;
        this.cooldown = this.stuck = 0;
        this.skip.Clear();
        this.noLadderWarned = false;
        this.lastLocation = null;
        this.monsterWait = this.eatTries = 0;
    }

    public void OnWarped() => this.Reset();

    // ---- every tick -----------------------------------------------------------------------------------------------

    public void Tick()
    {
        if (!this.Running)
            return;

        Farmer player = Game1.player;
        if (!StardewModdingAPI.Context.IsWorldReady)
            return;
        if (Game1.currentLocation is not MineShaft mine)
        {
            this.Stop("Left the mine. Auto Miner stopped.");
            return;
        }

        // wait out menus, cutscenes, fades and warps
        if (Game1.activeClickableMenu != null || Game1.eventUp || Game1.dialogueUp || Game1.isWarping || Game1.fadeToBlack || Game1.globalFade || Game1.currentMinigame != null)
            return;

        // a touch on the joystick or a button means the player wants control back
        if (Game1.virtualJoypad?.TouchingJoystickOrButton == true)
        {
            this.Stop("You took control. Auto Miner stopped.");
            return;
        }

        string key = mine.NameOrUniqueName ?? "";
        if (this.lastLocation != key)
        {
            this.Reset();
            this.lastLocation = key;
        }

        if (Game1.timeOfDay >= LateHour)
        {
            this.Stop("It is very late. Auto Miner stopped so you do not pass out.");
            return;
        }
        if (player.freeSpotsInInventory() <= 0)
        {
            this.Stop("Your backpack is full. Auto Miner stopped.");
            return;
        }

        // a swing or a meal in progress
        if (player.isEating || player.UsingTool)
        {
            this.swinging = this.swinging || player.UsingTool;
            return;
        }
        if (this.eating)
        {
            this.eating = false;
        }
        if (this.swinging)
        {
            this.swinging = false;
            this.AfterSwing(mine);
        }
        if (player.IsBusyDoingSomething() && player.controller == null)
            return;

        // eating comes first: a hungry farmer next to a monster still needs the meal
        if (this.Cfg.EatWhenLow && this.NeedsFood())
        {
            float now = player.health + player.Stamina;
            if (now > this.eatMark)
                this.eatTries = 0;
            if (this.eatTries < 4 && this.TryEat())
            {
                this.eatMark = now;
                this.eatTries++;
                this.Status = "Eating";
                return;
            }
            this.Stop(this.eatTries >= 4 ? "Eating did not help. Auto Miner stopped." : "Low on health or energy and there is no food. Auto Miner stopped.");
            return;
        }

        // monsters: stop walking and wait until the player has dealt with them
        if (this.Cfg.PauseNearMonsters && this.MonsterNear(mine))
        {
            player.controller = null;
            player.Halt();
            this.Status = "Paused: monster nearby";
            if (++this.monsterWait > MonsterWait)
                this.Stop("A monster is still close. Auto Miner stopped.");
            return;
        }
        this.monsterWait = 0;

        if (player.Stamina < 4f)
        {
            this.Stop("Out of energy. Auto Miner stopped.");
            return;
        }

        // walking: just watch that we are not stuck
        if (player.controller != null)
        {
            this.stuck = Vector2.DistanceSquared(player.Position, this.lastPos) < 0.25f ? this.stuck + 1 : 0;
            this.lastPos = player.Position;
            if (this.stuck > 120)
            {
                this.GiveUpJob();
                player.controller = null;
            }
            return;
        }
        this.stuck = 0;

        if (this.cooldown > 0)
        {
            this.cooldown--;
            return;
        }

        if (this.job == null)
        {
            this.job = this.Plan(mine);
            if (this.job == null)
            {
                this.cooldown = 30;
                this.OnNothingToDo(mine);
                return;
            }
        }

        this.Work(mine);
    }

    private void OnNothingToDo(MineShaft mine)
    {
        if (this.Cfg.GoDown && !this.noLadderWarned && !this.LadderKnown(mine))
        {
            this.noLadderWarned = true;   // plain stone is now wanted, so this only happens when even that is gone
            this.Stop("No ladder found on this level. Auto Miner stopped.");
            return;
        }
        this.Stop("Nothing left to do here. Auto Miner stopped.");
    }

    // ---- work on the current job -----------------------------------------------------------------------------------

    private void Work(MineShaft mine)
    {
        Job j = this.job!;
        Farmer player = Game1.player;
        this.Status = j.Label;

        if (player.TilePoint != j.Stand)
        {
            // walk (or walk again, if the path was lost on the way)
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
            player.controller = new PathFindController(j.Path, mine, player, j.Stand);
            j.Path = null;
            this.lastPos = player.Position;
            return;
        }

        int dir = DirectionTo(j.Stand, j.Tile);
        if (j.Ladder)
        {
            player.faceDirection(dir);
            mine.checkAction(new Location(j.Tile.X, j.Tile.Y), Game1.viewport, player);
            this.job = null;   // a new level follows (a warp), or the question dialogue is open
            this.cooldown = 60;
            return;
        }
        if (j.Kind == Kind.Forage)
        {
            player.faceDirection(dir);
            mine.checkAction(new Location(j.Tile.X, j.Tile.Y), Game1.viewport, player);
            this.job = null;
            return;
        }

        if (!this.StillThere(mine, j))
        {
            this.job = null;
            return;
        }
        if (j.Swings >= MaxSwings)
        {
            this.GiveUpJob();
            return;
        }

        int slot = this.ToolSlot(j.Kind == Kind.Twig ? typeof(Axe) : typeof(Pickaxe));
        if (slot < 0)
        {
            this.GiveUpJob();
            return;
        }
        player.CurrentToolIndex = slot;
        player.faceDirection(dir);
        player.lastClick = new Vector2(j.Tile.X * 64 + 32, j.Tile.Y * 64 + 32);
        player.BeginUsingTool();
        j.Swings++;
        this.swinging = true;
    }

    private void AfterSwing(MineShaft mine)
    {
        if (this.job != null && !this.StillThere(mine, this.job))
            this.job = null;   // it broke; whatever it dropped lands next to the farmer and is picked up
    }

    private void GiveUpJob()
    {
        if (this.job != null)
            this.skip.Add(this.job.Tile);
        this.job = null;
    }

    private bool StillThere(MineShaft mine, Job j)
    {
        if (j.Clump != null)
            return mine.resourceClumps.Contains(j.Clump);
        return mine.Objects.TryGetValue(new Vector2(j.Tile.X, j.Tile.Y), out SObject? o) && o != null && Classify(o) == j.Kind;
    }

    // ---- choosing what to do ---------------------------------------------------------------------------------------

    private bool Wants(Kind kind, bool ladderKnown) => kind switch
    {
        Kind.Ore => this.Cfg.Ores,
        Kind.Gem => this.Cfg.Gems,
        Kind.Boulder => this.Cfg.Boulders,
        Kind.Stone => this.Cfg.Stone || (this.Cfg.GoDown && !ladderKnown),   // stones hide the way down
        Kind.Crate => this.Cfg.Crates,
        Kind.Forage => this.Cfg.Forage,
        _ => false
    };

    private static Kind? Classify(SObject o)
    {
        if (o is BreakableContainer)
            return Kind.Crate;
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
            return Kind.Stone;
        }
        if (o.IsSpawnedObject && o.isForage())
            return Kind.Forage;
        return null;
    }

    private record Thing(Kind Kind, Point Tile, ResourceClump? Clump, Point[] Footprint);

    private Job? Plan(MineShaft mine)
    {
        Farmer player = Game1.player;
        Point me = player.TilePoint;
        bool ladderKnown = this.LadderKnown(mine);

        var wanted = new List<Thing>();
        var obstacles = new List<Thing>();
        bool haveAxe = this.ToolSlot<Axe>() >= 0;

        foreach (var pair in mine.Objects.Pairs)
        {
            Point tile = new((int)pair.Key.X, (int)pair.Key.Y);
            if (this.skip.Contains(tile) || pair.Value == null)
                continue;
            Kind? kind = Classify(pair.Value);
            if (kind == null)
                continue;
            var thing = new Thing(kind.Value, tile, null, new[] { tile });
            if (this.Wants(kind.Value, ladderKnown))
                wanted.Add(thing);
            else if (kind != Kind.Twig || haveAxe)
                obstacles.Add(thing);
        }
        foreach (ResourceClump clump in mine.resourceClumps)
        {
            Point tile = new((int)clump.Tile.X, (int)clump.Tile.Y);
            if (this.skip.Contains(tile))
                continue;
            var foot = new List<Point>();
            for (int x = 0; x < clump.width.Value; x++)
                for (int y = 0; y < clump.height.Value; y++)
                    foot.Add(new Point(tile.X + x, tile.Y + y));
            if (clump.parentSheetIndex.Value is 600 or 602)
                continue;   // stumps and logs need an axe; they are not mined
            var thing = new Thing(Kind.Boulder, tile, clump, foot.ToArray());
            if (this.Cfg.Boulders)
                wanted.Add(thing);
        }

        // 1. the nearest wanted thing which can be reached
        foreach (Thing t in wanted.OrderBy(t => Distance(me, t.Tile)).Take(Look))
        {
            Job? j = this.JobFor(mine, me, t, "Mining " + Name(t.Kind));
            if (j != null)
                return j;
        }

        // 2. wanted things exist but something is in the way: break the obstacle which leads toward the nearest of them
        if (wanted.Count > 0)
        {
            Point goal = wanted.OrderBy(t => Distance(me, t.Tile)).First().Tile;
            Job? best = null;
            int bestScore = int.MaxValue;
            foreach (Thing t in obstacles.OrderBy(t => Distance(t.Tile, goal)).Take(Look))
            {
                Job? j = this.JobFor(mine, me, t, "Clearing the way");
                if (j == null)
                    continue;
                int score = (j.Path?.Count ?? 0) + 2 * Distance(t.Tile, goal) + Penalty(t.Kind);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = j;
                }
            }
            return best;
        }

        // 3. nothing wanted is left: go down, if asked to
        if (this.Cfg.GoDown && ladderKnown)
        {
            foreach (Point ladder in this.Ladders(mine).OrderBy(l => Distance(me, l)))
            {
                Job? j = this.JobFor(mine, me, new Thing(Kind.Stone, ladder, null, new[] { ladder }), "Going down");
                if (j != null)
                {
                    j.Ladder = true;
                    return j;
                }
            }
        }
        return null;
    }

    private Job? JobFor(MineShaft mine, Point me, Thing t, string label)
    {
        var around = new List<Point>();
        foreach (Point f in t.Footprint)
        {
            foreach (Point d in new[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) })
            {
                Point s = new(f.X + d.X, f.Y + d.Y);
                if (!t.Footprint.Contains(s) && !around.Contains(s))
                    around.Add(s);
            }
        }

        foreach (Point stand in around.OrderBy(s => Distance(me, s)).Take(3))
        {
            Stack<Point>? path = stand == me ? new Stack<Point>() : this.FindPath(mine, me, stand);
            if (path == null)
                continue;
            Point tile = t.Footprint.OrderBy(f => Distance(stand, f)).First();
            return new Job { Kind = t.Kind, Tile = tile, Stand = stand, Path = path, Clump = t.Clump, Label = label };
        }
        return null;
    }

    private Stack<Point>? FindPath(MineShaft mine, Point from, Point to)
    {
        try
        {
            return PathFindController.findPath(from, to, PathFindController.isAtEndPoint, mine, Game1.player, PathLimit);
        }
        catch
        {
            return null;
        }
    }

    // ---- ladders ---------------------------------------------------------------------------------------------------

    private IEnumerable<Point> Ladders(MineShaft mine)
    {
        int width = mine.Map.DisplayWidth / 64, height = mine.Map.DisplayHeight / 64;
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

    private bool LadderKnown(MineShaft mine) => this.Ladders(mine).Any();

    // ---- eating and monsters --------------------------------------------------------------------------------------

    private bool NeedsFood()
    {
        Farmer p = Game1.player;
        float line = this.Cfg.EatAt / 100f;
        return p.health < p.maxHealth * line || p.Stamina < p.MaxStamina * line;
    }

    private bool TryEat()
    {
        Farmer p = Game1.player;
        int best = -1, bestScore = int.MinValue;
        for (int i = 0; i < p.Items.Count; i++)
        {
            if (p.Items[i] is not SObject food || food.Edibility <= 0 || food.QualifiedItemId == "(O)434" || food.Category == SObject.artisanGoodsCategory)
                continue;
            int score = food.Edibility + (food.Category == SObject.CookingCategory ? 1000 : 0);   // cooked food first, then the strongest
            if (score > bestScore)
            {
                bestScore = score;
                best = i;
            }
        }
        if (best < 0)
            return false;

        p.controller = null;
        p.Halt();
        if (this.job != null)
            this.job.Path = null;
        p.CurrentToolIndex = best;
        p.eatHeldObject();
        this.eating = true;
        return true;
    }

    private bool MonsterNear(MineShaft mine)
    {
        Vector2 me = Game1.player.Position;
        foreach (NPC npc in mine.characters)
        {
            if (npc is Monster m && !m.IsInvisible && Vector2.Distance(m.Position, me) < 64 * 4)
                return true;
        }
        return false;
    }

    // ---- small helpers ---------------------------------------------------------------------------------------------

    private int ToolSlot<T>() where T : Tool => this.ToolSlot(typeof(T));

    private int ToolSlot(Type type)
    {
        IList<Item> items = Game1.player.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && type.IsInstanceOfType(items[i]))
                return i;
        }
        return -1;
    }

    /// <summary>Between two things that block the way, break the plain one first (not the crate the player switched off).</summary>
    private static int Penalty(Kind kind) => kind switch
    {
        Kind.Stone or Kind.Twig or Kind.Weeds => 0,
        Kind.Ore or Kind.Gem or Kind.Boulder => 6,
        _ => 14
    };

    private static int Distance(Point a, Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);

    private static int DirectionTo(Point from, Point to)
    {
        if (to.Y < from.Y) return 0;
        if (to.X > from.X) return 1;
        if (to.Y > from.Y) return 2;
        return 3;
    }

    private static string Name(Kind kind) => kind switch
    {
        Kind.Ore => "ore",
        Kind.Gem => "a gem stone",
        Kind.Boulder => "a boulder",
        Kind.Stone => "stone",
        Kind.Crate => "a crate",
        Kind.Forage => "forage",
        Kind.Weeds => "weeds",
        _ => "something"
    };
}
