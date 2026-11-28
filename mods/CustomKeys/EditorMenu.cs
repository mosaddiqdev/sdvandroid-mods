using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace CustomKeys;

/// <summary>Layout editor: drag keys, change them, add or delete them.</summary>
internal class EditorMenu : IClickableMenu
{
    private enum Screen { Layout, PickKey, TypeName }

    private static readonly SButton[] AllKeys = Enum.GetValues<SButton>()
        .Where(p => p != SButton.None && p != SButton.MouseLeft)
        .Distinct()
        .ToArray();

    private static readonly (string Title, SButton[] Keys)[] Tabs =
    {
        ("Common", Parse("Y N Escape Enter Space Tab E F M C X F1 F2 F3 F4 F5 F8 F12 LeftShift LeftControl")),
        ("A-Z", Parse("A B C D E F G H I J K L M N O P Q R S T U V W X Y Z")),
        ("0-9", Parse("D0 D1 D2 D3 D4 D5 D6 D7 D8 D9")),
        ("F keys", Parse("F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 F11 F12")),
        ("All", AllKeys)
    };

    private const int GridSize = 32;
    private const int MinSize = 32, MaxSize = 400, SizeStep = 4;
    private const int MinOpacity = 5, MaxOpacity = 100, OpacityStep = 5;   // percent

    /// <summary>A labelled slider with - and + buttons, working in whole numbers.</summary>
    private record Slider(string Label, Rectangle Row, Rectangle Track, int Min, int Max, int Step, Func<int> Get, Action<int> Set);

    private readonly ModConfig config;
    private readonly Action save;
    private readonly List<(Rectangle Area, string Text, Action OnTap)> buttons = new();

    private Screen screen = Screen.Layout;
    private readonly List<Slider> sliders = new();
    private Slider? sliding;
    private KeyDef? selected;
    private KeyDef? dragging;
    private Point grab;
    private bool adding;
    private int page;
    private int tab;
    private bool panelAtTop;
    private string? confirm;   // the destructive action waiting for a second tap
    private Rectangle panel;
    private string typed = "";
    private Task<string>? keyboard;
    private KeyDef? naming;

    public EditorMenu(ModConfig config, Action save)
    {
        this.config = config;
        this.save = save;
        this.Rebuild();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        // apply the phone keyboard's result on the game thread
        if (this.keyboard is not { IsCompleted: true } done)
            return;

        this.keyboard = null;
        if (done.IsFaulted)
            this.UseLetterPad();
        else if (!done.IsCanceled && this.naming != null && !string.IsNullOrWhiteSpace(done.Result))
        {
            // the game font can't draw every character (e.g. emoji)
            string name = new(done.Result.Trim().Where(c => Game1.smallFont.Characters.Contains(c)).Take(16).ToArray());
            if (name.Length > 0)
                this.naming.Name = name;
        }
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.keyboard != null)
            return;

        foreach (var button in this.buttons)
        {
            if (button.Area.Contains(x, y))
            {
                Game1.playSound("smallSelect");
                if (button.Text != "Delete" && button.Text != "Copy to all" && button.Text != "Sure?")
                    this.confirm = null;
                button.OnTap();
                this.Rebuild();
                return;
            }
        }

        foreach (Slider slider in this.sliders)
        {
            if (slider.Track.Contains(x, y))
            {
                this.confirm = null;
                this.sliding = slider;
                this.Slide(slider, x);
                this.Rebuild();
                return;
            }
        }

        // taps on the panel itself never reach the keys underneath
        if (this.screen != Screen.Layout || this.panel.Contains(x, y))
            return;

        KeyDef? hit = this.config.Keys
            .Concat(this.BuiltInButtons())
            .LastOrDefault(k => Ui.Bounds(k).Contains(x, y));
        if (hit != null)
        {
            Rectangle r = Ui.Bounds(hit);
            this.selected = this.dragging = hit;
            this.confirm = null;
            // keep the panel on the other half of the screen from the selected key
            this.panelAtTop = r.Center.Y > UiView.Rect.Height / 2;
            Game1.playSound("smallSelect");
            this.grab = new Point(x - r.X, y - r.Y);
            this.Rebuild();
        }
        else if (this.selected != null)
        {
            this.selected = null;
            this.confirm = null;
            this.Rebuild();
        }
    }

    public override void leftClickHeld(int x, int y)
    {
        if (this.sliding != null)
        {
            this.Slide(this.sliding, x);
            return;
        }

        if (this.dragging == null)
            return;

        var view = UiView.Rect;
        int left = x - this.grab.X, top = y - this.grab.Y;
        if (this.config.SnapToGrid)
        {
            left = (int)Math.Round(left / (float)GridSize) * GridSize;
            top = (int)Math.Round(top / (float)GridSize) * GridSize;
        }

        this.dragging.X = Math.Clamp(left, 0, Math.Max(0, view.Width - this.dragging.Width)) / (float)view.Width;
        this.dragging.Y = Math.Clamp(top, 0, Math.Max(0, view.Height - this.dragging.Height)) / (float)view.Height;
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.dragging = null;
        this.sliding = null;
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.Rebuild();
    }

    protected override void cleanupBeforeExit()
    {
        this.save();
        base.cleanupBeforeExit();
    }

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, new Rectangle(0, 0, UiView.Rect.Width, UiView.Rect.Height), Color.Black * 0.4f);

        if (this.screen == Screen.Layout)
        {
            if (this.config.SnapToGrid)
            {
                for (int x = 0; x < UiView.Rect.Width; x += GridSize)
                    b.Draw(Game1.staminaRect, new Rectangle(x, 0, 1, UiView.Rect.Height), Color.White * 0.15f);
                for (int y = 0; y < UiView.Rect.Height; y += GridSize)
                    b.Draw(Game1.staminaRect, new Rectangle(0, y, UiView.Rect.Width, 1), Color.White * 0.15f);
            }

            foreach (KeyDef k in this.config.Keys)
            {
                // hidden keys stay here, faded and badged, so they can be shown again
                Ui.Box(b, Ui.Bounds(k), k.Name, this.EditorOpacity(k), k.Style);
                if (k.Hidden)
                    Ui.HiddenBadge(b, Ui.Bounds(k));
            }
            if (this.config.ShowHideButton)
                Ui.HideButton(b, this.config.HideButton, false, this.EditorOpacity(this.config.HideButton));
            if (this.config.ShowEditButton)
                Ui.KeyboardButton(b, this.config.EditButton, this.EditorOpacity(this.config.EditButton));
            if (this.selected != null)
                Ui.Outline(b, Ui.Bounds(this.selected));
        }

        Ui.Panel(b, this.panel);

        string title = this.screen switch
        {
            Screen.PickKey => $"Pick a key  ({this.page + 1}/{this.PageCount()})",
            Screen.TypeName => "Name: " + this.typed + "_",
            _ => this.selected == null ? "Tap a key to edit, drag to move"
                : this.selected == this.config.EditButton ? "Keyboard button"
                : this.selected == this.config.HideButton ? "Hide button"
                : $"{this.selected.Name} ({this.selected.Key})"
        };
        Ui.Text(b, new Rectangle(this.panel.X + 16, this.panel.Y + 16, this.panel.Width - 32, 44), title);

        foreach (Slider slider in this.sliders)
        {
            Rectangle row = slider.Row;
            int value = slider.Get();
            Ui.Text(b, new Rectangle(row.X, row.Y, 112, row.Height), slider.Label);
            Ui.Slider(b, slider.Track, (value - slider.Min) / (float)(slider.Max - slider.Min));
            Ui.Text(b, new Rectangle(row.Right - 80, row.Y, 80, row.Height), slider.Label == "Opacity" ? value + "%" : value.ToString());
        }

        foreach (var button in this.buttons)
        {
            bool activeTab = this.screen == Screen.PickKey && button.Text == Tabs[this.tab].Title;
            Ui.Box(b, button.Area, button.Text, 1f, active: activeTab || button.Text == "Sure?");
        }

        this.drawMouse(b);
    }

    /// <summary>Recreate the panel and its buttons for the current screen.</summary>
    private void Rebuild()
    {
        this.buttons.Clear();
        this.sliders.Clear();
        int width = UiView.Rect.Width, height = UiView.Rect.Height;

        if (this.screen == Screen.Layout)
        {
            var tools = new List<(string, Action)>();
            KeyDef? k = this.selected;
            if (k == null)
            {
                tools.Add(("Add key", this.OpenAdd));
                tools.Add(($"Snap: {OnOff(this.config.SnapToGrid)}", () => this.config.SnapToGrid = !this.config.SnapToGrid));
                tools.Add(($"Eye: {OnOff(this.config.ShowHideButton)}", () => this.config.ShowHideButton = !this.config.ShowHideButton));
                tools.Add(($"Menus: {OnOff(this.config.ShowKeysInMenus)}", () => this.config.ShowKeysInMenus = !this.config.ShowKeysInMenus));
            }
            else
            {
                bool userKey = this.config.Keys.Contains(k);
                if (userKey)
                {
                    tools.Add(("Name", () => this.AskName(k)));
                    tools.Add(("Key", () => { this.adding = false; this.page = 0; this.screen = Screen.PickKey; }));
                    tools.Add((k.Shape.ToString(), () => this.NextShape(k)));
                }
                tools.Add((k.Style.ToString(), () => k.Style = k.Style == KeyStyle.Parchment ? KeyStyle.Wood : KeyStyle.Parchment));
                if (userKey)
                {
                    tools.Add((this.confirm == "copy" ? "Sure?" : "Copy to all", () => this.CopyToAll(k)));
                    tools.Add((k.Hidden ? "Show" : "Hide", () => k.Hidden = !k.Hidden));
                    tools.Add((this.confirm == "delete" ? "Sure?" : "Delete", () => this.Delete(k)));
                }
            }
            tools.Add(("Move menu", () => this.panelAtTop = !this.panelAtTop));
            tools.Add(("Done", () => this.exitThisMenu()));

            int columns = Math.Min(tools.Count, 5);
            int panelWidth = Math.Min(width - 16, 5 * 144 + 48);
            int sliderSpace = k == null ? 0 : 2 * 56;
            int panelHeight = 80 + sliderSpace + (tools.Count + columns - 1) / columns * 64;
            this.panel = new Rectangle((width - panelWidth) / 2, this.panelAtTop ? 8 : height - panelHeight - 8, panelWidth, panelHeight);

            if (k != null)
            {
                this.AddSlider("Size", this.panel.Y + 64, MinSize, MaxSize, SizeStep,
                    () => k.Height, value => this.SetSize(k, value));
                this.AddSlider("Opacity", this.panel.Y + 120, MinOpacity, MaxOpacity, OpacityStep,
                    () => (int)Math.Round(k.Opacity * 100), value => k.Opacity = value / 100f);
            }
            this.AddGrid(tools, columns, this.panel.Y + 64 + sliderSpace, 64);
            return;
        }

        // the other screens fill the display
        this.panel = new Rectangle(8, 8, width - 16, height - 16);
        int bottom = this.panel.Bottom - 88;

        if (this.screen == Screen.PickKey)
        {
            this.AddGrid(Tabs.Select((t, i) => (t.Title, (Action)(() => { this.tab = i; this.page = 0; }))).ToList(), Tabs.Length, this.panel.Y + 68, 64);

            var cells = Tabs[this.tab].Keys.Skip(this.page * this.PageSize()).Take(this.PageSize())
                .Select(key => (Label(key), (Action)(() => this.ChooseKey(key))))
                .ToList();
            this.AddGrid(cells, this.Columns(), this.panel.Y + 144, 72);

            this.AddGrid(new List<(string, Action)>
            {
                ("< Prev", () => this.page = (this.page + this.PageCount() - 1) % this.PageCount()),
                ("Cancel", () => this.screen = Screen.Layout),
                ("Next >", () => this.page = (this.page + 1) % this.PageCount())
            }, 3, bottom, 72);
        }
        else
        {
            var cells = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-?!"
                .Select(c => (c.ToString(), (Action)(() => this.Type(c))))
                .ToList();
            this.AddGrid(cells, 13, this.panel.Y + 68, Math.Min(72, (bottom - this.panel.Y - 76) / 6));

            this.AddGrid(new List<(string, Action)>
            {
                ("Space", () => this.Type(' ')),
                ("Erase", () => { if (this.typed.Length > 0) this.typed = this.typed[..^1]; }),
                ("Cancel", () => this.screen = Screen.Layout),
                ("OK", () =>
                {
                    if (this.selected != null && this.typed.Trim().Length > 0)
                        this.selected.Name = this.typed.Trim();
                    this.screen = Screen.Layout;
                })
            }, 4, bottom, 72);
        }
    }

    private void AddSlider(string label, int top, int min, int max, int step, Func<int> get, Action<int> set)
    {
        Rectangle row = new(this.panel.X + 24, top, this.panel.Width - 48, 52);
        Rectangle minus = new(row.X + 112, row.Y, 56, row.Height);
        Rectangle plus = new(row.Right - 144, row.Y, 56, row.Height);
        Rectangle track = new(minus.Right + 12, row.Y, plus.X - minus.Right - 24, row.Height);

        this.sliders.Add(new Slider(label, row, track, min, max, step, get, set));
        this.buttons.Add((minus, "-", () => set(Math.Clamp(get() - step, min, max))));
        this.buttons.Add((plus, "+", () => set(Math.Clamp(get() + step, min, max))));
    }

    /// <summary>Set a slider from the finger's position, in whole steps.</summary>
    private void Slide(Slider slider, int x)
    {
        float position = Math.Clamp((x - slider.Track.X - 20) / (float)Math.Max(1, slider.Track.Width - 40), 0f, 1f);
        int steps = (int)Math.Round(position * (slider.Max - slider.Min) / slider.Step);
        slider.Set(Math.Clamp(slider.Min + steps * slider.Step, slider.Min, slider.Max));
    }

    /// <summary>Faint buttons are drawn a bit stronger here so they can still be found.</summary>
    private float EditorOpacity(KeyDef k)
    {
        float opacity = k == this.selected ? k.Opacity : Math.Max(k.Opacity, 0.35f);
        return k.Hidden ? opacity * 0.5f : opacity;
    }

    /// <summary>Set a button's size (its height), keeping its proportions.</summary>
    private void SetSize(KeyDef k, int size)
    {
        float ratio = k == this.config.EditButton ? 1.5f
            : k == this.config.HideButton ? 1.25f
            : k.Shape switch { KeyShape.Wide => 1.75f, KeyShape.Long => 2.5f, _ => 1f };
        k.Height = size;
        k.Width = (int)Math.Round(size * ratio);
    }

    private void NextShape(KeyDef k)
    {
        k.Shape = (KeyShape)(((int)k.Shape + 1) % 3);
        this.SetSize(k, k.Height);
    }

    /// <summary>Give every key this key's look, on the second tap.</summary>
    private void CopyToAll(KeyDef source)
    {
        if (this.confirm != "copy")
        {
            this.confirm = "copy";
            return;
        }

        foreach (KeyDef k in this.config.Keys)
        {
            k.Shape = source.Shape;
            k.Style = source.Style;
            k.Opacity = source.Opacity;
            this.SetSize(k, source.Height);
        }
        this.confirm = null;
        this.save();
    }

    private void AddGrid(List<(string Text, Action OnTap)> cells, int columns, int top, int cellHeight)
    {
        int cellWidth = Math.Min(144, (this.panel.Width - 40) / columns);
        int left = this.panel.X + (this.panel.Width - cellWidth * columns) / 2;

        for (int i = 0; i < cells.Count; i++)
        {
            Rectangle area = new(left + i % columns * cellWidth, top + i / columns * cellHeight, cellWidth - 8, cellHeight - 8);
            this.buttons.Add((area, cells[i].Text, cells[i].OnTap));
        }
    }

    private int Columns() => Math.Clamp((UiView.Rect.Width - 56) / 144, 4, 8);

    private int PageSize() => this.Columns() * Math.Max(1, (UiView.Rect.Height - 256) / 72);

    private int PageCount() => Math.Max(1, (Tabs[this.tab].Keys.Length + this.PageSize() - 1) / this.PageSize());

    private static SButton[] Parse(string names) => names.Split(' ').Select(Enum.Parse<SButton>).ToArray();

    /// <summary>A readable label, e.g. "5" rather than "D5".</summary>
    private static string Label(SButton key)
    {
        string name = key.ToString();
        return name.Length == 2 && name[0] == 'D' && char.IsDigit(name[1]) ? name[1..] : name;
    }

    private static string OnOff(bool value) => value ? "On" : "Off";

    private IEnumerable<KeyDef> BuiltInButtons()
    {
        if (this.config.ShowHideButton)
            yield return this.config.HideButton;
        if (this.config.ShowEditButton)
            yield return this.config.EditButton;
    }

    private void OpenAdd()
    {
        this.adding = true;
        this.tab = 0;
        this.page = 0;
        this.screen = Screen.PickKey;
    }

    /// <summary>Delete a key on the second tap, so one slip doesn't lose it.</summary>
    private void Delete(KeyDef k)
    {
        if (this.confirm != "delete")
        {
            this.confirm = "delete";
            return;
        }

        Game1.playSound("trashcan");

        this.config.Keys.Remove(k);
        this.selected = null;
        this.confirm = null;
        this.save();
    }

    private void ChooseKey(SButton key)
    {
        if (this.adding)
        {
            this.selected = new KeyDef { Key = key.ToString(), Name = Label(key), Y = 0.35f };
            this.config.Keys.Add(this.selected);
            this.panelAtTop = false;
        }
        else if (this.selected != null)
            this.selected.Key = key.ToString();

        this.screen = Screen.Layout;
    }

    /// <summary>Open the device keyboard, or the built-in letter pad if this game build has none.</summary>
    private void AskName(KeyDef k)
    {
        this.naming = k;
        try
        {
            // found at runtime, since not every MonoGame build includes it
            var show = typeof(Vector2).Assembly
                .GetType("Microsoft.Xna.Framework.Input.KeyboardInput")
                ?.GetMethod("Show", new[] { typeof(string), typeof(string), typeof(string), typeof(bool) });
            this.keyboard = show?.Invoke(null, new object[] { "Key name", "Shown on the button", k.Name, false }) as Task<string>;
        }
        catch (Exception)
        {
            this.keyboard = null;
        }

        if (this.keyboard == null)
            this.UseLetterPad();
    }

    private void UseLetterPad()
    {
        this.typed = this.naming?.Name ?? "";
        this.screen = Screen.TypeName;
        this.Rebuild();
    }

    private void Type(char c)
    {
        if (this.typed.Length < 16)
            this.typed += c;
    }
}
