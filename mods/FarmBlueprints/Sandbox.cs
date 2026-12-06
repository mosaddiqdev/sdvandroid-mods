using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace FarmBlueprints;

/// <summary>
/// The empty practice farm. It is a copy of your farm's map made by hand and never put in the game's list of places, so it
/// can't be saved. The game itself treats a place named "Temp..." as temporary, which is what keeps it updating and drawing.
/// </summary>
internal class Sandbox
{
    public const string PlaceName = "Temp_FarmBlueprints";
    public const string FreeKey = "You.FarmBlueprints/Free";

    private GameLocation? origin;
    private Point originTile;
    private int originFacing;

    public GameLocation? Place { get; private set; }

    public bool Active => this.Place != null && Game1.currentLocation == this.Place;

    public bool Enter(IMonitor monitor)
    {
        try
        {
            this.origin = Game1.currentLocation;
            this.originTile = Game1.player.TilePoint;
            this.originFacing = Game1.player.FacingDirection;

            string map = Game1.getFarm()?.mapPath.Value ?? "Maps/Farm";
            var place = new GameLocation(map, PlaceName);
            place.objects.Clear();
            place.terrainFeatures.Clear();
            place.resourceClumps.Clear();
            place.largeTerrainFeatures.Clear();
            place.buildings.Clear();
            place.furniture.Clear();
            place.characters.Clear();
            place.warps.Clear();       // no walking off the edge into the real valley
            place.doors.Clear();
            place.isFarm.Value = true; // so soil can be tilled and trees planted
            if (!place.IsTemporary)
            {
                // the game marks a place temporary from its name; if that didn't happen, do it by hand
                typeof(GameLocation).GetProperty(nameof(GameLocation.IsTemporary))?.GetSetMethod(true)?.Invoke(place, new object[] { true });
                if (!place.IsTemporary)
                    monitor.Log("The practice farm is not marked temporary by the game; it may not update properly.", LogLevel.Warn);
            }

            Point spawn = this.FindSpawn(place);
            this.Place = place;
            Game1.warpFarmer(new LocationRequest(PlaceName, false, place), spawn.X, spawn.Y, 2);
            return true;
        }
        catch (Exception ex)
        {
            monitor.Log("Couldn't make the practice farm: " + ex, LogLevel.Error);
            this.Place = null;
            return false;
        }
    }

    private Point FindSpawn(GameLocation place)
    {
        Point wanted = this.origin is Farm ? this.originTile : Game1.getFarm()?.GetMainFarmHouseEntry() ?? new Point(64, 15);
        for (int radius = 0; radius < 60; radius++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        continue;
                    var tile = new Vector2(wanted.X + dx, wanted.Y + dy);
                    if (place.isTileOnMap(tile) && place.CanItemBePlacedHere(tile))
                        return tile.ToPoint();
                }
            }
        }
        return wanted;
    }

    /// <summary>Hold the clock still and keep the player fresh while designing.</summary>
    public void Tick()
    {
        if (!this.Active)
            return;
        Game1.gameTimeInterval = 0;
        Farmer who = Game1.player;
        who.Stamina = who.MaxStamina;
        who.health = who.maxHealth;
    }

    /// <summary>Take back every free item, and go back to where the player was.</summary>
    public void Leave()
    {
        StripFreeItems();
        GameLocation? back = this.origin ?? Game1.getLocationFromName("FarmHouse");
        if (back != null && this.Active)
        {
            Point tile = this.origin != null ? this.originTile : new Point(8, 8);
            Game1.warpFarmer(new LocationRequest(back.NameOrUniqueName, back.isStructure.Value, back), tile.X, tile.Y, this.originFacing);
        }
    }

    public void Forget()
    {
        this.Place = null;
        this.origin = null;
    }

    public static void StripFreeItems()
    {
        var items = Game1.player.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].modData.ContainsKey(FreeKey))
                items[i] = null;
        }
    }
}
