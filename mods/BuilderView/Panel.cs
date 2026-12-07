using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BuilderView;

internal abstract record Row;
internal record TitleRow(string Text, Action Close) : Row;
internal record SectionRow(string Text) : Row;
internal record SegRow(string Label, string[] Options, int Selected, Action<int> Pick) : Row;
internal record SwitchRow(string Label, bool On, Action Toggle) : Row;
internal record ZoomRow(int Percent, Action Out, Action In, Action Fit) : Row;
internal record ButtonRow(string Label, Action Tap) : Row;

/// <summary>
/// One panel docked at the left edge, built from a few parts: a title, section labels, segmented choices which show every
/// option at once, switches, a zoom stepper and a button. Dark and quiet so the farm stays the brightest thing on screen;
/// one light fill marks what is selected; thin lines, not boxes, separate things; one spacing step (8) for everything.
/// </summary>
internal class Panel
{
    private static readonly Color Ink = new(18, 18, 20);
    private static readonly Color Line = Color.White * 0.16f;
    private static readonly Color Dim = Color.White * 0.62f;
    private static readonly Color Active = new(244, 234, 208);
    private static readonly Color ActiveText = new(40, 24, 12);

    private const int Step = 8, Pad = Step * 2, LabelWidth = 104, Hair = 2;

    private readonly List<(Rectangle Rect, Action Tap)> hits = new();

    public Rectangle Area { get; private set; }

    public void Clear()
    {
        this.hits.Clear();
        this.Area = Rectangle.Empty;
    }

    public void Draw(SpriteBatch b, IList<Row> rows)
    {
        this.hits.Clear();
        Rectangle view = UiView.Rect;
        int width = Math.Min(504, (int)(view.Width * 0.55f));
        int rowHeight = 56;

        int Height(Row row, int rh) => row switch { TitleRow => 72, SectionRow => 48, _ => rh };
        int total = rows.Sum(r => Height(r, rowHeight)) + Pad;
        int room = view.Height - Step * 4;
        if (total > room)
        {
            int plain = rows.Count(r => r is not (TitleRow or SectionRow));
            rowHeight = Math.Max(40, rowHeight - (total - room + plain - 1) / Math.Max(1, plain));
            total = rows.Sum(r => Height(r, rowHeight)) + Pad;
        }

        var panel = new Rectangle(Step * 2, Step * 2, width, Math.Min(total, room));
        this.Area = panel;
        Ui.Fill(b, panel, Ink * 0.88f);
        Outline(b, panel, Line);

        int y = panel.Y;
        foreach (Row row in rows)
        {
            int h = Height(row, rowHeight);
            var band = new Rectangle(panel.X, y, panel.Width, h);
            var inner = new Rectangle(band.X + Pad, band.Y, band.Width - Pad * 2, band.Height);
            switch (row)
            {
                case TitleRow t:
                    Ui.Text(b, new Rectangle(inner.X, y, inner.Width - 64, h), t.Text, Color.White, bold: true, scale: 1.1f);
                    var close = new Rectangle(inner.Right - 56, y + (h - 56) / 2, 56, 56);
                    Cross(b, close, Dim);
                    this.hits.Add((close, t.Close));
                    Ui.Fill(b, new Rectangle(band.X, band.Bottom - Hair, band.Width, Hair), Line);
                    break;

                case SectionRow s:
                    Ui.Text(b, new Rectangle(inner.X, y + Step, inner.Width, h - Step), s.Text.ToUpperInvariant(), Dim, scale: 0.8f);
                    break;

                case SegRow seg:
                    Ui.Text(b, new Rectangle(inner.X, y, LabelWidth, h), seg.Label, Color.White * 0.85f);
                    this.Segmented(b, new Rectangle(inner.X + LabelWidth, y + 6, inner.Width - LabelWidth, h - 12), seg);
                    break;

                case SwitchRow sw:
                    Ui.Text(b, new Rectangle(inner.X, y, inner.Width - 80, h), sw.Label, Color.White * 0.85f);
                    this.Switch(b, new Rectangle(inner.Right - 64, y + (h - 32) / 2, 64, 32), sw.On);
                    this.hits.Add((band, sw.Toggle));
                    break;

                case ZoomRow z:
                    Ui.Text(b, new Rectangle(inner.X, y, LabelWidth, h), "Zoom", Color.White * 0.85f);
                    int x = inner.X + LabelWidth;
                    int top = y + 6, box = h - 12;
                    this.Small(b, new Rectangle(x, top, 56, box), "-", z.Out);
                    Ui.Text(b, new Rectangle(x + 56, top, 88, box), z.Percent + "%", Color.White, bold: true, center: true);
                    this.Small(b, new Rectangle(x + 144, top, 56, box), "+", z.In);
                    this.Small(b, new Rectangle(inner.Right - 88, top, 88, box), "Fit", z.Fit);
                    break;

                case ButtonRow btn:
                    Ui.Fill(b, new Rectangle(band.X, y, band.Width, Hair), Line);
                    this.Small(b, new Rectangle(inner.X, y + 8, inner.Width, h - 8 - Step / 2), btn.Label, btn.Tap);
                    break;
            }
            y += h;
        }
    }

    private void Segmented(SpriteBatch b, Rectangle r, SegRow seg)
    {
        Outline(b, r, Line);
        int n = seg.Options.Length;
        for (int i = 0; i < n; i++)
        {
            int left = r.X + r.Width * i / n, right = r.X + r.Width * (i + 1) / n;
            var cell = new Rectangle(left, r.Y, right - left, r.Height);
            bool on = i == seg.Selected;
            if (on)
                Ui.Fill(b, new Rectangle(cell.X + Hair, cell.Y + Hair, cell.Width - Hair * 2, cell.Height - Hair * 2), Active);
            Ui.Text(b, cell, seg.Options[i], on ? ActiveText : Dim, bold: on, center: true, scale: 0.95f);
            int index = i;
            this.hits.Add((cell, () => seg.Pick(index)));
        }
    }

    private void Switch(SpriteBatch b, Rectangle r, bool on)
    {
        if (on)
            Ui.Fill(b, r, Active);
        else
            Outline(b, r, Color.White * 0.3f);
        int knob = r.Height - Step;
        int x = on ? r.Right - knob - Step / 2 : r.X + Step / 2;
        Ui.Fill(b, new Rectangle(x, r.Y + Step / 2, knob, knob), on ? ActiveText : Dim);
    }

    private void Small(SpriteBatch b, Rectangle r, string label, Action tap)
    {
        Outline(b, r, Color.White * 0.3f);
        Ui.Text(b, r, label, Color.White, bold: true, center: true);
        this.hits.Add((r, tap));
    }

    private static void Outline(SpriteBatch b, Rectangle r, Color color)
    {
        Ui.Fill(b, new Rectangle(r.X, r.Y, r.Width, Hair), color);
        Ui.Fill(b, new Rectangle(r.X, r.Bottom - Hair, r.Width, Hair), color);
        Ui.Fill(b, new Rectangle(r.X, r.Y, Hair, r.Height), color);
        Ui.Fill(b, new Rectangle(r.Right - Hair, r.Y, Hair, r.Height), color);
    }

    /// <summary>A close mark, a pixel-art cross.</summary>
    private static void Cross(SpriteBatch b, Rectangle r, Color color)
    {
        const int Size = 7, Unit = 4;
        int left = r.Center.X - Size * Unit / 2, top = r.Center.Y - Size * Unit / 2;
        for (int i = 0; i < Size; i++)
        {
            Ui.Fill(b, new Rectangle(left + i * Unit, top + i * Unit, Unit, Unit), color);
            Ui.Fill(b, new Rectangle(left + (Size - 1 - i) * Unit, top + i * Unit, Unit, Unit), color);
        }
    }

    /// <summary>Run the tap on a control. Anywhere else on the panel is swallowed so it can't reach the game.</summary>
    public bool Tap(Point point)
    {
        foreach (var (rect, tap) in this.hits)
        {
            if (rect.Contains(point))
            {
                tap();
                return true;
            }
        }
        return this.Area.Contains(point);
    }
}
