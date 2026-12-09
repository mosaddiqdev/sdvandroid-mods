using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AutoMiner;

internal abstract record Row;
internal record TitleRow(string Text, Action Close) : Row;
internal record SectionRow(string Text) : Row;
internal record SegRow(string Label, string[] Options, int Selected, Action<int> Pick) : Row;
internal record SwitchRow(string Label, bool On, Action Toggle) : Row;
internal record ButtonRow(string Label, Action Tap) : Row;
internal record StepRow(string Label, string Value, Action Less, Action More) : Row;

/// <summary>
/// One panel docked at the left edge, drawn like the game's own menus: the wooden frame, parchment colours, brown text,
/// the game's checkbox for each switch, and tab-like buttons for choices which show every option at once.
/// </summary>
internal class Panel
{
    private const int Step = 8, Pad = 28, LabelWidth = 112;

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
        int width = Math.Min(520, (int)(view.Width * 0.58f));
        int rowHeight = 56;

        int Height(Row row, int rh) => row switch { TitleRow => 64, SectionRow => 44, ButtonRow => rh + 12, _ => rh };
        int total = rows.Sum(r => Height(r, rowHeight)) + Pad * 2;
        int room = view.Height - Step * 2;
        if (total > room)
        {
            int plain = rows.Count(r => r is not (TitleRow or SectionRow));
            rowHeight = Math.Max(40, rowHeight - (total - room + plain - 1) / Math.Max(1, plain));
            total = rows.Sum(r => Height(r, rowHeight)) + Pad * 2;
        }

        var panel = new Rectangle(Step, Step, width, Math.Min(total, room));
        this.Area = panel;
        Ui.Panel(b, panel);

        int y = panel.Y + Pad;
        foreach (Row row in rows)
        {
            int h = Height(row, rowHeight);
            var band = new Rectangle(panel.X, y, panel.Width, h);
            var inner = new Rectangle(band.X + Pad, band.Y, band.Width - Pad * 2, band.Height);
            switch (row)
            {
                case TitleRow t:
                    Ui.Text(b, new Rectangle(inner.X, y, inner.Width - 64, h - 8), t.Text, Theme.Text, bold: true, scale: 1.25f);
                    var close = new Rectangle(inner.Right - 56, y + (h - 8 - 56) / 2, 56, 56);
                    Ui.IconButton(b, close, Icon.Close, Theme.Muted);
                    this.hits.Add((close, t.Close));
                    Ui.Fill(b, new Rectangle(inner.X, band.Bottom - 6, inner.Width, 2), Theme.Border);
                    break;

                case SectionRow s:
                    Ui.Text(b, new Rectangle(inner.X, y + Step, inner.Width, h - Step), s.Text, Theme.Muted, bold: true, scale: 0.9f);
                    break;

                case SegRow seg:
                    Ui.Text(b, new Rectangle(inner.X, y, LabelWidth, h), seg.Label, Theme.Text);
                    this.Segmented(b, new Rectangle(inner.X + LabelWidth, y + 4, inner.Width - LabelWidth, h - 8), seg);
                    break;

                case SwitchRow sw:
                    Ui.Text(b, new Rectangle(inner.X, y, inner.Width - 52, h), sw.Label, Theme.Text);
                    Ui.Check(b, inner.Right - 36, y + (h - 36) / 2, sw.On);
                    this.hits.Add((band, sw.Toggle));
                    break;

                case StepRow st:
                    Ui.Text(b, new Rectangle(inner.X, y, LabelWidth + 40, h), st.Label, Theme.Text);
                    int bx = inner.Right - 200;
                    var less = new Rectangle(bx, y + 4, 56, h - 8);
                    var more = new Rectangle(inner.Right - 56, y + 4, 56, h - 8);
                    Ui.Button(b, less, "-");
                    Ui.Text(b, new Rectangle(bx + 56, y, 88, h), st.Value, Theme.Text, bold: true, center: true);
                    Ui.Button(b, more, "+");
                    this.hits.Add((less, st.Less));
                    this.hits.Add((more, st.More));
                    break;

                case ButtonRow btn:
                    var r = new Rectangle(inner.X, y + 12, inner.Width, h - 12);
                    Ui.Button(b, r, btn.Label, primary: true);
                    this.hits.Add((r, btn.Tap));
                    break;
            }
            y += h;
        }
    }

    /// <summary>Every option side by side, the chosen one lit like a selected tab.</summary>
    private void Segmented(SpriteBatch b, Rectangle r, SegRow seg)
    {
        const int Gap = 4;
        int n = seg.Options.Length;
        for (int i = 0; i < n; i++)
        {
            int left = r.X + (r.Width + Gap) * i / n, right = r.X + (r.Width + Gap) * (i + 1) / n - Gap;
            var cell = new Rectangle(left, r.Y, right - left, r.Height);
            bool on = i == seg.Selected;
            Ui.Card(b, cell, on ? Theme.Selected : Theme.Surface, on ? Theme.Accent : Theme.Border);
            Ui.Text(b, cell, seg.Options[i], on ? Theme.Text : Theme.Muted, bold: on, center: true, scale: 0.95f);
            int index = i;
            this.hits.Add((cell, () => seg.Pick(index)));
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
