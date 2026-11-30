using System;

namespace SoftValley;

/// <summary>Which of the game's pictures are outdoor scenery. People, items, menus and indoor art are left alone.</summary>
internal static class Targets
{
    private static readonly string[] Seasons = { "spring_", "summer_", "fall_", "winter_" };

    public static bool Matches(string assetName)
    {
        string name = assetName.Replace('\\', '/').ToLowerInvariant();

        // the seasonal outdoor tile sheets (farm, town, beach, ...)
        if (name.StartsWith("maps/", StringComparison.Ordinal))
        {
            string file = name.Substring("maps/".Length);
            return file.IndexOf('/') < 0 && Array.Exists(Seasons, s => file.StartsWith(s, StringComparison.Ordinal));
        }

        return name.StartsWith("terrainfeatures/tree", StringComparison.Ordinal)
            || name is "terrainfeatures/grass" or "terrainfeatures/mushroom_tree" or "terrainfeatures/hoedirt"
                or "terrainfeatures/hoedirtdark" or "terrainfeatures/hoedirtsnow" or "tilesheets/bushes"
                or "tilesheets/fruittrees";
    }

    public static bool IsWinter(string assetName) =>
        assetName.Contains("winter", StringComparison.OrdinalIgnoreCase)
        || assetName.Contains("snow", StringComparison.OrdinalIgnoreCase);
}
