using Microsoft.Xna.Framework;

namespace MachineMap;

/// <summary>The three states, the same colours on the screen and over the machines in the world.</summary>
internal static class Colors
{
    public static readonly Color Ready = new(98, 196, 84);      // leaf green: take it
    public static readonly Color Working = new(255, 184, 52);   // amber: busy
    public static readonly Color Empty = new(112, 150, 196);    // river blue: put something in

    public static Color Of(Status status) => status switch
    {
        Status.Ready => Ready,
        Status.Working => Working,
        _ => Empty
    };

    public static string Word(Status status) => status switch
    {
        Status.Ready => "ready",
        Status.Working => "working",
        _ => "empty"
    };
}
