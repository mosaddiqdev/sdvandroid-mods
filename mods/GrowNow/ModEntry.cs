using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;
using StardewValley.TerrainFeatures;

namespace GrowNow;

/// <summary>An on-screen button grows every crop everywhere to harvest size, using the game's own Crop.growCompletely.</summary>
public class ModEntry : Mod
{
    private const int W = 120, H = 64;

    private ModConfig config = new();
    private Rectangle button;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.Display.RenderedHud += this.OnRenderedHud;
        helper.Events.Input.ButtonPressed += this.OnButtonPressed;
    }

    private bool CanShow => Context.IsWorldReady && Context.IsPlayerFree && Game1.activeClickableMenu == null && !Game1.eventUp;

    private void OnRenderedHud(object? sender, RenderedHudEventArgs e)
    {
        if (!this.CanShow)
            return;
        int vw = Game1.uiViewport.Width, vh = Game1.uiViewport.Height;
        this.button = new Rectangle(vw * this.config.ButtonX / 100, vh * this.config.ButtonY / 100, W, H);
        IClickableMenu.drawTextureBox(e.SpriteBatch, Game1.menuTexture, new Rectangle(0, 256, 60, 60), this.button.X, this.button.Y,
            this.button.Width, this.button.Height, Color.White, 1f, false);
        string label = "Grow";
        Vector2 size = Game1.dialogueFont.MeasureString(label);
        Utility.drawTextWithShadow(e.SpriteBatch, label, Game1.dialogueFont,
            new Vector2(this.button.Center.X - size.X / 2f, this.button.Center.Y - size.Y / 2f + 2), Game1.textColor);
    }

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button != SButton.MouseLeft || !this.CanShow)
            return;
        Vector2 at = Utility.ModifyCoordinatesForUIScale(e.Cursor.ScreenPixels);
        if (!this.button.Contains((int)at.X, (int)at.Y))
            return;
        this.Helper.Input.Suppress(e.Button);
        Game1.playSound("bigSelect");

        int grown = 0;
        Utility.ForEachLocation(loc =>
        {
            foreach (var pair in loc.terrainFeatures.Pairs)
                grown += GrowDirt(pair.Value as HoeDirt);
            foreach (var pair in loc.objects.Pairs)
                grown += GrowDirt(pair.Value is StardewValley.Objects.IndoorPot pot ? pot.hoeDirt.Value : null);
            return true;
        });
        Game1.addHUDMessage(new HUDMessage(grown == 0 ? "No crops to grow." : $"Grew {grown} crop{(grown == 1 ? "" : "s")}.") { noIcon = true });
    }

    private static int GrowDirt(HoeDirt? dirt)
    {
        Crop? crop = dirt?.crop;
        if (crop == null || crop.dead.Value || crop.currentPhase.Value >= crop.phaseDays.Count - 1)
            return 0;
        crop.growCompletely();
        return 1;
    }
}
