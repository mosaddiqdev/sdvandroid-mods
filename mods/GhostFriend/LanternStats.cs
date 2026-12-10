namespace GhostFriend;

/// <summary>What each level of the Hooded Lantern gives. One place, so the effect, the ghost and the description agree.</summary>
internal static class LanternStats
{
    public const int MaxLevel = 4;

    /// <summary>Extra walking speed (a coffee gives 1).</summary>
    public static float Speed(int level) => 0.25f + 0.25f * level;

    /// <summary>How far, in tiles, the spirit will go to fetch something.</summary>
    public static int Tiles(int level) => 4 + level;

    /// <summary>Seconds between fetches.</summary>
    public static int Seconds(int level) => 7 - level;

    /// <summary>Radius of the light it carries.</summary>
    public static float Light(int level) => 2.5f + 0.5f * level;

    public static readonly string[] HueNames = { "Pale", "Dusk", "Ember" };
}
