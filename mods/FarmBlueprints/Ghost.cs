using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;

namespace FarmBlueprints;

internal enum Fit { Done, Missing, Blocked }

/// <summary>
/// A see-through copy of a blueprint, drawn over the real place. Pieces in place are left out, empty spots show the piece
/// as it will look, and spots where something else stands get a red tile.
/// </summary>
internal class Ghost
{
    private const int CheckEvery = 12;

    private readonly Dictionary<Piece, object?> things = new();
    private readonly HashSet<Piece> broken = new();
    private Fit[] fits = Array.Empty<Fit>();
    private int age;

    public Blueprint? Plan { get; private set; }
    public GameLocation? Place { get; private set; }
    public int Dx { get; private set; }
    public int Dy { get; private set; }
    public int Done { get; private set; }
    public bool On => this.Plan != null;

    public void Show(Blueprint plan, GameLocation place)
    {
        this.Plan = plan;
        this.Place = place;
        this.Dx = this.Dy = 0;
        this.Reset();
    }

    public void Hide()
    {
        this.Plan = null;
        this.Place = null;
        this.Reset();
    }

    public void Move(int dx, int dy)
    {
        this.Dx += dx;
        this.Dy += dy;
        this.Reset();
    }

    private void Reset()
    {
        this.things.Clear();
        this.broken.Clear();
        this.fits = Array.Empty<Fit>();
        this.age = CheckEvery;
    }

    private void Check()
    {
        if (this.Plan == null || this.Place == null)
            return;
        if (this.fits.Length != this.Plan.Pieces.Count)
            this.fits = new Fit[this.Plan.Pieces.Count];
        int done = 0;
        for (int i = 0; i < this.fits.Length; i++)
        {
            this.fits[i] = Fits(this.Place, this.Plan.Pieces[i], this.Dx, this.Dy);
            if (this.fits[i] == Fit.Done)
                done++;
        }
        this.Done = done;
    }

    /// <summary>Whether a piece is in place, its spot is free, or something else is in the way.</summary>
    public static Fit Fits(GameLocation where, Piece piece, int dx, int dy)
    {
        int x = piece.X + dx, y = piece.Y + dy;
        var tile = new Vector2(x, y);
        var rect = new Rectangle(x * 64, y * 64, 64, 64);

        switch (piece.Kind)
        {
            case PieceKind.Building:
            {
                Point size = Game1.buildingData.TryGetValue(piece.Id, out var data) ? data.Size : new Point(1, 1);
                var area = new Rectangle(x, y, size.X, size.Y);
                if (where.buildings.Any(b => b.buildingType.Value == piece.Id && b.tileX.Value == x && b.tileY.Value == y))
                    return Fit.Done;
                return where.buildings.Any(b => area.Intersects(new Rectangle(b.tileX.Value, b.tileY.Value, b.tilesWide.Value, b.tilesHigh.Value)))
                    ? Fit.Blocked : Fit.Missing;
            }

            case PieceKind.Furniture:
                if (where.furniture.Any(f => f.QualifiedItemId == piece.Id && f.TileLocation == tile))
                    return Fit.Done;
                return where.furniture.Any(f => f.GetBoundingBox().Intersects(rect)) || where.objects.ContainsKey(tile) ? Fit.Blocked : Fit.Missing;

            case PieceKind.Object:
                if (where.objects.TryGetValue(tile, out SObject? there))
                    return there.QualifiedItemId == piece.Id ? Fit.Done : Fit.Blocked;
                if (where.terrainFeatures.TryGetValue(tile, out var feature) && feature is not Flooring)
                    return Fit.Blocked;
                return where.getBuildingAt(tile) != null || where.furniture.Any(f => f.GetBoundingBox().Intersects(rect)) ? Fit.Blocked : Fit.Missing;

            case PieceKind.Floor:
                if (where.terrainFeatures.TryGetValue(tile, out var floor))
                    return floor is Flooring f && f.whichFloor.Value == piece.Extra ? Fit.Done : Fit.Blocked;
                return where.getBuildingAt(tile) != null ? Fit.Blocked : Fit.Missing;

            default:   // trees
                if (where.terrainFeatures.TryGetValue(tile, out var plant))
                {
                    bool same = piece.Kind == PieceKind.Tree
                        ? plant is Tree t && t.treeType.Value == piece.Extra
                        : plant is FruitTree ft && ft.treeId.Value == piece.Extra;
                    return same ? Fit.Done : Fit.Blocked;
                }
                return where.objects.ContainsKey(tile) || where.getBuildingAt(tile) != null ? Fit.Blocked : Fit.Missing;
        }
    }

    public void Draw(SpriteBatch b, int strength, bool showDone)
    {
        if (this.Plan == null || this.Place == null || Game1.currentLocation != this.Place)
            return;
        if (++this.age >= CheckEvery)
        {
            this.age = 0;
            this.Check();
        }

        var view = Game1.viewport;
        float zoom = Math.Max(0.1f, Math.Min(1f, Game1.options.zoomLevel));
        float wide = Game1.graphics.GraphicsDevice.Viewport.Width / zoom + 256, high = Game1.graphics.GraphicsDevice.Viewport.Height / zoom + 256;
        float solid = Math.Clamp(strength, 15, 100) / 100f;

        for (int i = 0; i < this.Plan.Pieces.Count && i < this.fits.Length; i++)
        {
            Piece piece = this.Plan.Pieces[i];
            Fit fit = this.fits[i];
            if (fit == Fit.Done && !showDone)
                continue;

            int x = (piece.X + this.Dx) * 64, y = (piece.Y + this.Dy) * 64;
            if (x - view.X < -320 || y - view.Y < -320 || x - view.X > wide || y - view.Y > high)
                continue;

            float alpha = fit == Fit.Done ? solid * 0.35f : fit == Fit.Blocked ? solid * 0.6f : solid;
            this.DrawPiece(b, piece, x, y, alpha);

            if (fit == Fit.Blocked)
                Outline(b, new Rectangle(x - view.X, y - view.Y, 64, 64), new Color(220, 40, 30), 0.85f, true);
            else if (fit == Fit.Missing)
                Outline(b, new Rectangle(x - view.X, y - view.Y, 64, 64), new Color(80, 170, 255), 0.55f, false);
        }
    }

    private static void Outline(SpriteBatch b, Rectangle r, Color color, float strength, bool fill)
    {
        if (fill)
            b.Draw(Game1.staminaRect, r, color * 0.28f);
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y, r.Width, 3), color * strength);
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Bottom - 3, r.Width, 3), color * strength);
        b.Draw(Game1.staminaRect, new Rectangle(r.X, r.Y + 3, 3, r.Height - 6), color * strength);
        b.Draw(Game1.staminaRect, new Rectangle(r.Right - 3, r.Y + 3, 3, r.Height - 6), color * strength);
    }

    private void DrawPiece(SpriteBatch b, Piece piece, int x, int y, float alpha)
    {
        int tx = piece.X + this.Dx, ty = piece.Y + this.Dy;
        var tile = new Vector2(tx, ty);
        if (!this.broken.Contains(piece))
        {
            try
            {
                if (!this.things.TryGetValue(piece, out object? thing))
                    this.things[piece] = thing = this.Make(piece, tile);

                switch (thing)
                {
                    case Building building:
                        building.alpha = alpha;
                        building.draw(b);
                        return;
                    case Furniture furniture:
                        furniture.draw(b, tx, ty, alpha);
                        return;
                    case SObject obj:
                        obj.draw(b, tx, ty, alpha);
                        return;
                }
            }
            catch (Exception)
            {
                this.broken.Add(piece);   // draw its icon instead, from now on
            }
        }

        // trees and floors (and anything which would not draw) show their item's picture
        string id = piece.Kind == PieceKind.Building ? "(O)388" : piece.Item;
        if (!this.things.TryGetValue(piece, out object? icon) || icon is not Item)
            this.things[piece] = icon = ItemRegistry.Create(id);
        var at = Game1.GlobalToLocal(Game1.viewport, new Vector2(x, y));
        ((Item)icon!).drawInMenu(b, at, 1f, alpha, 0.9f, StackDrawType.Hide, Color.White, false);
    }

    private object? Make(Piece piece, Vector2 tile)
    {
        switch (piece.Kind)
        {
            case PieceKind.Building:
            {
                Building building = Building.CreateInstanceFromId(piece.Id, tile);
                building.daysOfConstructionLeft.Value = 0;
                if (!string.IsNullOrEmpty(piece.Extra))
                    building.skinId.Value = piece.Extra;
                return building;
            }

            case PieceKind.Furniture:
            {
                if (ItemRegistry.Create(piece.Id) is not Furniture furniture)
                    return null;
                for (int i = 0; i < 4 && furniture.currentRotation.Value != piece.Rotation; i++)
                    furniture.rotate();
                furniture.InitializeAtTile(tile);
                return furniture;
            }

            case PieceKind.Object:
            {
                if (ItemRegistry.Create(piece.Id) is not SObject obj)
                    return null;
                obj.TileLocation = tile;
                return obj;
            }

            default:
                return null;
        }
    }
}
