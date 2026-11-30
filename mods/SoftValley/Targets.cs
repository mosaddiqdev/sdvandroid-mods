using System;

namespace SoftValley;

/// <summary>Which of the game's pictures are recoloured.</summary>
internal static class Targets
{
    // light maps decide how night and lamps look, and the farmer is rebuilt from exact colours, so these stay as they are
    private static readonly string[] Never = { "fonts/", "loosesprites/lighting/", "characters/farmer/", "smapi/" };

    // left alone when only the world should change
    private static readonly string[] NotWorld = { "characters/", "portraits/", "animals/", "loosesprites/", "minigames/", "maps/menutiles" };

    public static bool Matches(string assetName, bool everything)
    {
        string name = assetName.Replace('\\', '/').ToLowerInvariant();
        bool Starts(string start) => name.StartsWith(start, StringComparison.Ordinal);
        return !Array.Exists(Never, Starts) && (everything || !Array.Exists(NotWorld, Starts));
    }

    public static bool IsWinter(string assetName) =>
        assetName.Contains("winter", StringComparison.OrdinalIgnoreCase)
        || assetName.Contains("snow", StringComparison.OrdinalIgnoreCase);
}
