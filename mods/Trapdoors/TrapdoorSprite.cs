using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace Trapdoors;

public enum DoorState { Idle, Alert, Open, Hold }

/// <summary>
/// One trapdoor lying on the ground. It is a temporary sprite of the location, so the game draws it flat on the ground
/// and the player and everything else walk over it.
/// </summary>
internal class TrapdoorSprite : TemporaryAnimatedSprite
{
    // the sheet is 16 frames of 20x28 pixels; the tile's top-left corner is at (2,10) in each frame
    public const int FrameWidth = 20, FrameHeight = 28, OriginX = 2, OriginY = 10;

    private readonly Texture2D sheet;
    private DoorState state;
    private int age;

    public Point Tile;
    public float Fade = 1f;

    public TrapdoorSprite(Texture2D sheet, Point tile)
    {
        this.sheet = sheet;
        this.Tile = tile;
        this.layerDepth = 0.0005f;
        this.totalNumberOfLoops = 99999;
        this.timeBasedMotion = false;
    }

    public void Set(DoorState next)
    {
        if (next == this.state)
            return;
        this.state = next;
        this.age = 0;
    }

    public void Step() => this.age++;

    private int Frame => this.state switch
    {
        DoorState.Idle => this.age / 12 % 4,
        DoorState.Alert => 4 + this.age / 8 % 4,
        DoorState.Open => 8 + System.Math.Min(3, this.age / 5),
        _ => 12 + this.age / 10 % 4,
    };

    public override bool update(GameTime time) => false;   // never goes away on its own

    public override void draw(SpriteBatch spriteBatch, bool localPosition = false, int xOffset = 0, int yOffset = 0, float extraAlpha = 1f)
    {
        Vector2 world = new(this.Tile.X * 64 - OriginX * 4, this.Tile.Y * 64 - OriginY * 4);
        Vector2 screen = localPosition ? world : Game1.GlobalToLocal(Game1.viewport, world);
        var source = new Rectangle(this.Frame * FrameWidth, 0, FrameWidth, FrameHeight);
        spriteBatch.Draw(this.sheet, screen, source, Color.White * this.Fade * extraAlpha, 0f, Vector2.Zero, 4f, SpriteEffects.None, this.layerDepth);
    }
}
