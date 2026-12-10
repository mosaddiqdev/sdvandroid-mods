using StardewModdingAPI;

namespace GrowNow;

internal class ModConfig
{
    /// <summary>The key that grows every crop. G is not used by the game.</summary>
    public SButton GrowKey { get; set; } = SButton.G;
}
