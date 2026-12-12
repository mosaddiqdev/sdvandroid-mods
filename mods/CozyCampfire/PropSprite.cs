using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace CozyCampfire;

/// <summary>
/// A piece of the campfire's extra look (a log seat or the glow on the ground). It is a temporary sprite of the location,
/// so the game draws it with the world and the player walks in front of or behind it correctly.
/// </summary>
internal class PropSprite : TemporaryAnimatedSprite
{
    private readonly Texture2D atlas;
    private readonly Rectangle source;
    private readonly bool flip;
    private readonly Vector2 world;   // top-left in world pixels

    public PropSprite(Texture2D atlas, Rectangle source, bool flip, Vector2 world, float depth)
    {
        this.atlas = atlas;
        this.source = source;
        this.flip = flip;
        this.world = world;
        this.layerDepth = depth;
        this.totalNumberOfLoops = 99999;
        this.timeBasedMotion = false;
    }

    public override bool update(GameTime time) => false;   // stays until we take it away

    public override void draw(SpriteBatch spriteBatch, bool localPosition = false, int xOffset = 0, int yOffset = 0, float extraAlpha = 1f)
    {
        Vector2 screen = localPosition ? this.world : Game1.GlobalToLocal(Game1.viewport, this.world);
        spriteBatch.Draw(this.atlas, screen, this.source, Color.White * extraAlpha, 0f, Vector2.Zero, 4f,
            this.flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, this.layerDepth);
    }
}
