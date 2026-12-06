using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace FarmBlueprints;

internal enum PieceKind { Object, Furniture, Floor, Tree, FruitTree, Building }

/// <summary>One thing in a blueprint: what it is and which tile it stands on (a building's top left tile).</summary>
internal class Piece
{
    public PieceKind Kind { get; set; }
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>The item's qualified id, or a building's type id.</summary>
    public string Id { get; set; } = "";

    /// <summary>Floor id, tree type, building skin: whatever else tells two pieces of the same item apart.</summary>
    public string? Extra { get; set; }

    public int Rotation { get; set; }

    /// <summary>The item it takes to make this piece (a seed for a tree). Empty for buildings.</summary>
    public string Item { get; set; } = "";
}

internal class Blueprint
{
    public int Version { get; set; } = 1;
    public string Name { get; set; } = "Blueprint";
    public string Made { get; set; } = "";
    public List<Piece> Pieces { get; set; } = new();

    [JsonIgnore]
    public string File { get; set; } = "";

    [JsonIgnore]
    public int Width => this.Pieces.Count == 0 ? 0 : this.Pieces.Max(p => p.X) - this.Pieces.Min(p => p.X) + 1;

    [JsonIgnore]
    public int Height => this.Pieces.Count == 0 ? 0 : this.Pieces.Max(p => p.Y) - this.Pieces.Min(p => p.Y) + 1;

    public string Describe()
    {
        var parts = new List<string>();
        foreach (PieceKind kind in Enum.GetValues<PieceKind>())
        {
            int n = this.Pieces.Count(p => p.Kind == kind);
            if (n > 0)
                parts.Add($"{n} {Label(kind, n)}");
        }
        return string.Join(", ", parts);
    }

    public static string Label(PieceKind kind, int n) => kind switch
    {
        PieceKind.Object => n == 1 ? "object" : "objects",
        PieceKind.Furniture => "furniture",
        PieceKind.Floor => n == 1 ? "floor tile" : "floor tiles",
        PieceKind.Tree => n == 1 ? "tree" : "trees",
        PieceKind.FruitTree => n == 1 ? "fruit tree" : "fruit trees",
        _ => n == 1 ? "building" : "buildings"
    };
}
