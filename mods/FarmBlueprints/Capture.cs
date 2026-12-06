using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace FarmBlueprints;

/// <summary>Reads what is standing in a place and turns it into blueprint pieces.</summary>
internal static class Capture
{
    public static Blueprint Of(GameLocation where, string name)
    {
        var plan = new Blueprint { Name = name, Made = DateTime.Now.ToString("yyyy-MM-dd") };

        foreach (var pair in where.objects.Pairs)
        {
            string id = pair.Value.QualifiedItemId;
            if (!string.IsNullOrEmpty(id))
                plan.Pieces.Add(new Piece { Kind = PieceKind.Object, X = (int)pair.Key.X, Y = (int)pair.Key.Y, Id = id, Item = id });
        }

        foreach (var furniture in where.furniture)
        {
            Point tile = furniture.TileLocation.ToPoint();
            plan.Pieces.Add(new Piece
            {
                Kind = PieceKind.Furniture, X = tile.X, Y = tile.Y, Id = furniture.QualifiedItemId, Item = furniture.QualifiedItemId,
                Rotation = furniture.currentRotation.Value
            });
        }

        foreach (var pair in where.terrainFeatures.Pairs)
        {
            int x = (int)pair.Key.X, y = (int)pair.Key.Y;
            switch (pair.Value)
            {
                case Flooring floor:
                    string? item = ItemOfFloor(floor.whichFloor.Value);
                    if (item != null)
                        plan.Pieces.Add(new Piece { Kind = PieceKind.Floor, X = x, Y = y, Id = item, Item = item, Extra = floor.whichFloor.Value });
                    break;

                case Tree tree:
                    string? seed = Tree.GetWildTreeSeedLookup().FirstOrDefault(p => p.Value.Contains(tree.treeType.Value)).Key;
                    if (seed != null)
                    {
                        string qualified = ItemRegistry.QualifyItemId(seed) ?? seed;
                        plan.Pieces.Add(new Piece { Kind = PieceKind.Tree, X = x, Y = y, Id = qualified, Item = qualified, Extra = tree.treeType.Value });
                    }
                    break;

                case FruitTree fruit:
                    string sapling = ItemRegistry.QualifyItemId(fruit.treeId.Value) ?? fruit.treeId.Value;
                    plan.Pieces.Add(new Piece { Kind = PieceKind.FruitTree, X = x, Y = y, Id = sapling, Item = sapling, Extra = fruit.treeId.Value });
                    break;
            }
        }

        foreach (var building in where.buildings)
        {
            plan.Pieces.Add(new Piece
            {
                Kind = PieceKind.Building, X = building.tileX.Value, Y = building.tileY.Value,
                Id = building.buildingType.Value, Extra = building.skinId.Value
            });
        }

        plan.Pieces = plan.Pieces.OrderBy(p => p.Y).ThenBy(p => p.X).ToList();
        return plan;
    }

    /// <summary>The item you place to get this floor or path.</summary>
    public static string? ItemOfFloor(string floorId)
    {
        if (Game1.floorPathData.TryGetValue(floorId, out var data) && !string.IsNullOrEmpty(data.ItemId))
            return ItemRegistry.QualifyItemId(data.ItemId) ?? data.ItemId;
        return null;
    }
}
