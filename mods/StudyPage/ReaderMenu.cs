using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;

namespace StudyPage;

/// <summary>Where the page was scrolled to, kept while the game runs so reopening it finds your place.</summary>
internal class ReaderState
{
    public float Scroll;
}

/// <summary>The whole screen is the page. The only control is the close button.</summary>
internal class ReaderMenu : IClickableMenu
{
    private enum Style { Body, H1, H2, H3, Bullet, Quote, Code, Rule, Gap }

    /// <summary>One wrapped line of the page.</summary>
    private record Row(string Text, Style Style, int Indent, float Top, float Height, string Marker, bool First);

    private const int Pad = 36;
    private static readonly RasterizerState ClipState = new() { ScissorTestEnable = true };
    private static HashSet<char>? known;

    private readonly string source;
    private readonly ReaderState state;
    private readonly int textSize;
    private readonly Func<bool> fingerDown;
    private readonly TouchScroll touch = new();

    private Rectangle close, body;
    private List<Row> rows = new();
    private float total, flingSpeed;
    private bool sawFingerDown;
    private int ticksSincePress;

    public ReaderMenu(string source, ReaderState state, int textSize, Func<bool> fingerDown)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.source = source;
        this.state = state;
        this.textSize = Math.Clamp(textSize, 80, 220);
        this.fingerDown = fingerDown;
        this.Layout();
    }

    private float MaxScroll => Math.Max(0, this.total - this.body.Height);

    /*********
    ** Layout
    *********/
    private void Layout()
    {
        this.close = new Rectangle(this.width - Pad - 56, Pad, 56, 56);

        // one centred column, narrow enough to read comfortably
        int columnWidth = Math.Min(this.width - Pad * 2, Math.Max(760, this.width * 70 / 100));
        int x = (this.width - columnWidth) / 2;
        this.body = new Rectangle(x, Pad, columnWidth, this.height - Pad * 2);
        this.Build();
        this.state.Scroll = Math.Clamp(this.state.Scroll, 0, this.MaxScroll);
    }

    /// <summary>The game's font has no glyphs for every character, and drawing one it lacks fails. Common ones are swapped for plain
    /// ones (arrows, dashes, quotes, sub and superscript digits); any other becomes "?".</summary>
    private static string Clean(string text)
    {
        known ??= new HashSet<char>(Game1.smallFont.Characters);
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            string? swap = c switch
            {
                '\r' => "",
                '\t' => "    ",
                '→' or '⇒' => "->",
                '←' => "<-",
                '⇌' or '⇄' => "<=>",
                '–' or '—' or '−' => "-",
                '‘' or '’' => "'",
                '“' or '”' => "\"",
                '×' => "x",
                '·' or '•' => ".",
                '°' => " deg",
                '≥' => ">=",
                '≤' => "<=",
                '≠' => "!=",
                '≈' => "~",
                'Δ' => "delta ",
                'µ' or 'μ' => "u",
                'α' => "alpha",
                'β' => "beta",
                'γ' => "gamma",
                'π' => "pi",
                'σ' => "sigma",
                'λ' => "lambda",
                '⁰' => "0", '¹' => "1", '²' => "2", '³' => "3", '⁴' => "4",
                '⁵' => "5", '⁶' => "6", '⁷' => "7", '⁸' => "8", '⁹' => "9",
                '⁺' => "+", '⁻' => "-",
                >= '₀' and <= '₉' => ((char)('0' + (c - '₀'))).ToString(),
                _ => null
            };
            sb.Append(swap ?? (c == '\n' || known.Contains(c) ? c.ToString() : "?"));
        }
        return sb.ToString();
    }

    /// <summary>Removes the markdown marks which can't be drawn (bold, italics, code ticks, link addresses).</summary>
    private static string Inline(string text)
    {
        text = Regex.Replace(text, @"!?\[([^\]]*)\]\([^)]*\)", "$1");
        text = text.Replace("**", "").Replace("__", "").Replace("`", "");
        text = Regex.Replace(text, @"(?<![\w*])\*(\S[^*]*?)\*(?![\w*])", "$1");
        text = Regex.Replace(text, @"(?<![\w_])_(\S[^_]*?)_(?![\w_])", "$1");
        return text.Trim();
    }

    private void Build()
    {
        float scale = this.textSize / 100f;
        var rows = new List<Row>();
        float y = 0;

        void Add(string text, Style style, int indent, string marker = "")
        {
            (SpriteFont font, float s, float gapBefore, float gapAfter) = Measure(style, scale);
            float room = this.body.Width - indent - (style == Style.Quote ? 24 : 0) - 8;
            List<string> lines = Wrap(text, font, s, room, style == Style.Code);
            y += gapBefore;
            float line = font.LineSpacing * s * (style is Style.H1 or Style.H2 ? 1.05f : 1.3f);
            for (int i = 0; i < lines.Count; i++)
            {
                rows.Add(new Row(lines[i], style, indent, y, line, i == 0 ? marker : "", i == 0));
                y += line;
            }
            y += gapAfter;
        }

        var paragraph = new List<string>();
        bool code = false;
        bool firstHeading = true;

        void Flush()
        {
            if (paragraph.Count == 0)
                return;
            Add(Inline(string.Join(" ", paragraph)), Style.Body, 0);
            paragraph.Clear();
        }

        foreach (string raw in Clean(this.source).Split('\n'))
        {
            string line = raw.TrimEnd();

            if (line.TrimStart().StartsWith("```"))
            {
                Flush();
                code = !code;
                continue;
            }
            if (code)
            {
                Add(line, Style.Code, 16);
                continue;
            }
            if (line.Trim().Length == 0)
            {
                Flush();
                continue;
            }

            string t = line.Trim();
            Match heading = Regex.Match(t, @"^(#{1,6})\s+(.*?)\s*#*$");
            if (heading.Success)
            {
                Flush();
                int level = heading.Groups[1].Length;
                Style style = level == 1 ? Style.H1 : level == 2 ? Style.H2 : Style.H3;
                Add(Inline(heading.Groups[2].Value), style, 0);
                if (style == Style.H1 && firstHeading)
                    firstHeading = false;
                continue;
            }
            if (Regex.IsMatch(t, @"^([-*_])(\s*\1){2,}$"))
            {
                Flush();
                Add("", Style.Rule, 0);
                continue;
            }
            Match item = Regex.Match(line, @"^(\s*)([-*+]|\d+[.)])\s+(.*)$");
            if (item.Success)
            {
                Flush();
                int level = item.Groups[1].Length / 2;
                string mark = item.Groups[2].Value;
                bool number = char.IsDigit(mark[0]);
                Add(Inline(item.Groups[3].Value), Style.Bullet, 36 + level * 32, number ? mark : "");
                continue;
            }
            if (t.StartsWith(">"))
            {
                Flush();
                Add(Inline(t.TrimStart('>', ' ')), Style.Quote, 8);
                continue;
            }
            if (t.StartsWith("|"))
            {
                Flush();
                string[] cells = t.Trim('|').Split('|').Select(c => c.Trim()).ToArray();
                if (cells.All(c => Regex.IsMatch(c, @"^:?-{2,}:?$")))
                    continue;   // the line under the table head
                Add(Inline(string.Join("   |   ", cells)), Style.Body, 8);
                continue;
            }
            paragraph.Add(t);
        }
        Flush();

        this.rows = rows;
        this.total = y + Pad;
    }

    private static (SpriteFont Font, float Scale, float Before, float After) Measure(Style style, float scale) => style switch
    {
        Style.H1 => (Game1.dialogueFont, scale * 0.95f, 26 * scale, 14 * scale),
        Style.H2 => (Game1.dialogueFont, scale * 0.72f, 22 * scale, 10 * scale),
        Style.H3 => (Game1.smallFont, scale * 1.2f, 16 * scale, 4 * scale),
        Style.Bullet => (Game1.smallFont, scale, 0, 3 * scale),
        Style.Quote => (Game1.smallFont, scale, 4 * scale, 8 * scale),
        Style.Code => (Game1.smallFont, scale * 0.9f, 0, 0),
        Style.Rule => (Game1.smallFont, scale, 10 * scale, 10 * scale),
        _ => (Game1.smallFont, scale, 0, 10 * scale)
    };

    private static List<string> Wrap(string text, SpriteFont font, float scale, float room, bool keepSpaces)
    {
        var lines = new List<string>();
        if (text.Length == 0)
        {
            lines.Add("");
            return lines;
        }
        room /= scale;
        string line = "";
        foreach (string word in keepSpaces ? new[] { text } : text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string candidate = line.Length == 0 ? word : line + " " + word;
            if (font.MeasureString(candidate).X <= room)
            {
                line = candidate;
                continue;
            }
            if (line.Length > 0)
                lines.Add(line);
            line = word;
            // a word wider than the page is cut into pieces
            while (line.Length > 1 && font.MeasureString(line).X > room)
            {
                int cut = line.Length - 1;
                while (cut > 1 && font.MeasureString(line.Substring(0, cut)).X > room)
                    cut--;
                lines.Add(line.Substring(0, cut));
                line = line.Substring(cut);
            }
        }
        lines.Add(line);
        return lines;
    }

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.touch.Active)
            return;
        this.touch.Press(x, y);
        this.flingSpeed = 0;
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (this.touch.Active)
            this.Scroll(this.touch.Drag(x, y));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);
        this.EndTouch();
    }

    private void EndTouch()
    {
        float fling = this.touch.FlingSpeed;
        if (this.touch.Release())
        {
            if (this.close.Contains(this.touch.StartX, this.touch.StartY))
            {
                Game1.playSound("bigDeSelect");
                this.exitThisMenu();
            }
        }
        else
            this.flingSpeed = Math.Clamp(fling, -90, 90);
    }

    private void Scroll(float pixels) => this.state.Scroll = Math.Clamp(this.state.Scroll + pixels, 0, this.MaxScroll);

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -90 : 90);

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.xPositionOnScreen = 0;
        this.yPositionOnScreen = 0;
        this.width = UiView.Rect.Width;
        this.height = UiView.Rect.Height;
        this.Layout();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        if (!this.touch.Active && Math.Abs(this.flingSpeed) > 0.4f)
        {
            float before = this.state.Scroll;
            this.Scroll(this.flingSpeed);
            this.flingSpeed = this.state.Scroll == before ? 0 : this.flingSpeed * 0.95f;
        }
        else if (!this.touch.Active)
            this.flingSpeed = 0;

        // backup in case the game doesn't report the finger lifting
        if (this.touch.Active)
        {
            this.touch.Tick();
            this.ticksSincePress++;
            if (this.fingerDown())
                this.sawFingerDown = true;
            else if (this.sawFingerDown || this.ticksSincePress > 30)
                this.EndTouch();
        }
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Panel(b, new Rectangle(0, 0, this.width, this.height));
        this.DrawText(b);
        Ui.IconButton(b, this.close, Icon.Close, Theme.Muted);
        this.drawMouse(b);
    }

    private void DrawText(SpriteBatch b)
    {
        Rectangle view = this.body;
        Rectangle old = b.GraphicsDevice.ScissorRectangle;
        b.End();
        b.GraphicsDevice.ScissorRectangle = Rectangle.Intersect(view, new Rectangle(0, 0, this.width, this.height));
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, ClipState);
        try
        {
            float scale = this.textSize / 100f;
            foreach (Row row in this.rows)
            {
                float y = view.Y + row.Top - this.state.Scroll;
                if (y + row.Height < view.Y || y > view.Bottom)
                    continue;
                this.DrawRow(b, row, view.X, y, scale);
            }
        }
        finally
        {
            b.End();
            b.GraphicsDevice.ScissorRectangle = old;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        }

        // a thin scroll mark, only when there is more than fits
        if (this.MaxScroll > 0)
        {
            int track = view.Height;
            int mark = Math.Max(40, (int)(track * track / (track + this.MaxScroll)));
            int y = view.Y + (int)((track - mark) * this.state.Scroll / this.MaxScroll);
            Ui.Fill(b, new Rectangle(view.Right + 10, y, 4, mark), Theme.Border);
        }
    }

    private void DrawRow(SpriteBatch b, Row row, int x, float y, float scale)
    {
        (SpriteFont font, float s, _, _) = Measure(row.Style, scale);
        var at = new Vector2(x + row.Indent, y);
        switch (row.Style)
        {
            case Style.Rule:
                Ui.Fill(b, new Rectangle(x, (int)y + 2, this.body.Width, 2), Theme.Border);
                return;
            case Style.H1:
            case Style.H2:
                Utility.drawTextWithShadow(b, row.Text, font, at, Theme.Text, s);
                if (row.Style == Style.H1)
                    Ui.Fill(b, new Rectangle(x, (int)(y + row.Height + 4), this.body.Width, 2), Theme.Border);
                return;
            case Style.H3:
                b.DrawString(font, row.Text, at, Theme.Accent, 0f, Vector2.Zero, s, SpriteEffects.None, 1f);
                b.DrawString(font, row.Text, at + new Vector2(1, 0), Theme.Accent, 0f, Vector2.Zero, s, SpriteEffects.None, 1f);
                return;
            case Style.Bullet:
                if (row.Marker.Length > 0 && row.First)
                    b.DrawString(font, row.Marker, new Vector2(at.X - 8 - font.MeasureString(row.Marker).X * s, y), Theme.Muted, 0f, Vector2.Zero, s, SpriteEffects.None, 1f);
                else if (row.First)
                {
                    int dot = Math.Max(6, (int)(8 * s));
                    int rowMiddle = (int)(y + font.LineSpacing * s * 0.5f);
                    Ui.Fill(b, new Rectangle((int)at.X - 22, rowMiddle - dot / 2, dot, dot), Theme.Accent);
                }
                break;
            case Style.Quote:
                Ui.Fill(b, new Rectangle(x + row.Indent, (int)y, 4, (int)row.Height), Theme.Border);
                at.X += 24;
                break;
        }
        if (row.Text.Length > 0)
        {
            Color color = row.Style is Style.Quote or Style.Code ? Theme.Muted : Theme.Text;
            b.DrawString(font, row.Text, at, color, 0f, Vector2.Zero, s, SpriteEffects.None, 1f);
        }
    }
}
