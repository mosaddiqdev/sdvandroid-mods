using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace EasyTouch;

/// <summary>
/// The computer version's clock, season and weather box, using the game's own artwork. It stays a <see cref="DayTimeMoneyBox"/>,
/// so the menu and journal buttons keep working; they only move down to sit under the taller box.
/// </summary>
internal class PcDateBox : DayTimeMoneyBox
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static readonly FieldInfo Size = Field("sourceRect");
    private static readonly FieldInfo OnlyMenuButton = Field("drawingJustTheMenuButton");

    private readonly Action<Exception> failed;

    private static FieldInfo Field(string name) =>
        typeof(DayTimeMoneyBox).GetField(name, Hidden) ?? throw new MissingFieldException(nameof(DayTimeMoneyBox), name);

    public PcDateBox(DayTimeMoneyBox game, Action<Exception> failed)
    {
        this.failed = failed;
        this.moneyDial = game.moneyDial;

        // the game places the box and its buttons from this size: 71 wide, and tall enough for the money box under it
        Size.SetValue(this, new Rectangle(0, 153, 71, 58));
    }

    public override void draw(SpriteBatch b)
    {
        try
        {
            this.DrawBox(b);
        }
        catch (Exception ex)
        {
            this.failed(ex);
        }
    }

    private void DrawBox(SpriteBatch b)
    {
        OnlyMenuButton.SetValue(this, false);
        int passed = Game1.currentGameTime.ElapsedGameTime.Milliseconds;
        if (this.timeShakeTimer > 0)
            this.timeShakeTimer -= passed;
        if (this.questPulseTimer > 0)
            this.questPulseTimer -= passed;
        if (this.whenToPulseTimer >= 0)
        {
            this.whenToPulseTimer -= passed;
            if (this.whenToPulseTimer <= 0)
            {
                this.whenToPulseTimer = 3000;
                if (Game1.player.hasNewQuestActivity())
                    this.questPulseTimer = 1000;
            }
        }

        // the game draws this box at its own scale
        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null,
            Matrix.CreateScale(Game1.DateTimeScale));

        Vector2 at = this.position;
        void Art(Vector2 offset, Rectangle source) =>
            b.Draw(Game1.mouseCursors, at + offset, source, Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.9f);
        void Text(string text, float centerY, Color color, Vector2 shake)
        {
            Vector2 size = Game1.dialogueFont.MeasureString(text);
            float scale = Math.Min(1f, 170f / Math.Max(1f, size.X));
            Vector2 spot = at + new Vector2(183f - size.X * scale / 2f, centerY - size.Y * scale / 2f) + shake;
            Utility.drawTextWithShadow(b, text, Game1.dialogueFont, spot, color, scale);
        }

        Art(Vector2.Zero, new Rectangle(333, 431, 71, 43));
        Text(Game1.shortDayDisplayNameFromDayOfSeason(Game1.dayOfMonth) + ". " + Game1.dayOfMonth, 43f, Game1.textColor, Vector2.Zero);
        Art(new Vector2(212f, 68f), new Rectangle(406, 441 + Utility.getSeasonNumber(Game1.currentSeason) * 8, 12, 8));
        Art(new Vector2(116f, 68f), new Rectangle(317 + 12 * Game1.weatherIcon, 421, 12, 8));

        // the time goes red after midnight, and shakes when the game asks
        Vector2 shake = this.timeShakeTimer > 0
            ? new Vector2(Game1.random.Next(-2, 3), Game1.random.Next(-2, 3))
            : Vector2.Zero;
        Text(Game1.getTimeOfDayString(Game1.timeOfDay), 133f, Game1.timeOfDay >= 2400 ? Color.Red : Game1.textColor, shake);

        // the dial's hand: half a turn from 6am to 2am
        float minutes = Game1.timeOfDay - Game1.timeOfDay % 100 + Game1.timeOfDay % 100 / 10 * 16.66f
            + Game1.gameTimeInterval / 7000f * 16.6f;
        float turn = (float)(Math.PI + Math.Min(Math.PI, (minutes - 600f) / 2000f * Math.PI));
        b.Draw(Game1.mouseCursors, at + new Vector2(88f, 88f), new Rectangle(324, 477, 7, 19), Color.White, turn,
            new Vector2(3f, 17f), 4f, SpriteEffects.None, 0.9f);

        if (Game1.player.hasVisibleQuests && this.questButton != null)
        {
            this.questButton.draw(b);
            if (this.questPulseTimer > 0)
            {
                float scale = 1f / Math.Max(300f, Math.Abs(this.questPulseTimer % 1000 - 500)) * 500f;
                b.Draw(Game1.mouseCursors, new Vector2(this.questButton.bounds.X + 32, this.questButton.bounds.Y + 32),
                    new Rectangle(395, 497, 3, 8), Color.White, 0f, new Vector2(2f, 4f), 4f * scale, SpriteEffects.None, 1f);
            }
        }
        this.buttonGameMenu?.draw(b);
        this.chatButton?.draw(b);

        // money box and numbers; the game's method leaves the batch back at normal scale
        this.drawMoneyBox(b);

        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
    }
}
