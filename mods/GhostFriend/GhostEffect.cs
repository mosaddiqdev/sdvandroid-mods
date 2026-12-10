using StardewValley;
using StardewValley.Objects.Trinkets;

namespace GhostFriend;

/// <summary>What the trinket does. The game builds this class from the trinket's data entry (TrinketEffectClass) and calls Update on it
/// every tick while the trinket sits in a trinket slot, so that is how the ghost knows it is wanted.</summary>
public class GhostEffect : TrinketEffect
{
    public GhostEffect(Trinket trinket)
        : base(trinket)
    {
    }

    public override bool GenerateRandomStats(Trinket trinket) => true;

    public override void Update(Farmer farmer, Microsoft.Xna.Framework.GameTime time, GameLocation location)
    {
        if (farmer.IsLocalPlayer)
            Ghost.SeenTick = Game1.ticks;
    }
}
