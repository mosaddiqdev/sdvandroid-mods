using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace MorningMeal;

/// <summary>Choose the foods: three slots on the left, every food you could pick on the right.</summary>
internal class MealMenu : IClickableMenu
{
    private enum Filter { Fridge, Dishes, Drinks, All }

    private sealed record Food(string Id, string Name, Item Icon, bool Dish, bool Drink);

    private const int Margin = 8, Pad = 24, Gap = 8, SlotHeight = 80, ButtonHeight = 52, MinRowHeight = 84;

    private readonly ModConfig config;
    private readonly Action save;
    private readonly Func<bool> fingerDown;
    private readonly IClickableMenu? previous;
    private readonly TouchScroll touch = new();
    private readonly List<Food> foods = new();
    private readonly Dictionary<string, int> inFridge = new();
    private readonly Dictionary<string, Item> icons = new();

    private List<Food> shown = new();
    private Filter filter;
    private int selected, firstRow;
    private bool sawFingerDown, closing;
    private int ticksSincePress;
    private Rectangle panel, left, right, list;

    public MealMenu(ModConfig config, Action save, Func<bool> fingerDown, IClickableMenu? previous)
        : base(0, 0, UiView.Rect.Width, UiView.Rect.Height)
    {
        this.config = config;
        this.save = save;
        this.fingerDown = fingerDown;
        this.previous = previous;
        this.exitFunction = this.Return;   // runs however the menu is closed
        config.Tidy();
        this.Load();
        this.Layout();
        this.selected = Math.Max(0, config.Meals.FindIndex(m => m.ItemId.Length == 0));
        this.filter = this.inFridge.Count > 0 ? Filter.Fridge : Filter.Dishes;
        this.Refilter();
    }

    private List<MealSlot> Slots => this.config.Meals;
    private MealSlot Current => this.Slots[this.selected];

    /*********
    ** Data
    *********/
    private void Load()
    {
        foreach (var (key, data) in Game1.objectData)
        {
            if (data.Edibility < 0)   // not edible, or something which hurts
                continue;
            string id = "(O)" + key;
            var parsed = ItemRegistry.GetData(id);
            if (parsed == null || parsed.IsErrorItem)
                continue;
            this.foods.Add(new Food(id, parsed.DisplayName, ItemRegistry.Create(id), data.Category == SObject.CookingCategory, data.IsDrink));
        }
        this.foods.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));

        // what the fridges hold right now (nothing to count before a save is loaded)
        if (Context.IsWorldReady && Game1.player != null)
        {
            foreach (Chest fridge in Meals.Fridges(Game1.player, this.config.UseMiniFridges))
            {
                foreach (Item? item in fridge.Items)
                {
                    if (item != null && this.foods.Any(f => f.Id == item.QualifiedItemId))
                        this.inFridge[item.QualifiedItemId] = this.inFridge.GetValueOrDefault(item.QualifiedItemId) + item.Stack;
                }
            }
        }
    }

    private void Refilter()
    {
        this.shown = this.foods.Where(f => this.filter switch
        {
            Filter.Fridge => this.inFridge.ContainsKey(f.Id),
            Filter.Dishes => f.Dish,
            Filter.Drinks => f.Drink,
            _ => true
        }).ToList();
        this.firstRow = TouchScroll.Clamp(this.firstRow, this.shown.Count, this.VisibleRows);
    }

    private Item IconFor(string id)
    {
        if (!this.icons.TryGetValue(id, out Item? icon))
            this.icons[id] = icon = ItemRegistry.Create(id);
        return icon;
    }

    /*********
    ** Layout
    *********/
    private void Layout()
    {
        this.panel = new Rectangle(Margin, Margin, this.width - Margin * 2, this.height - Margin * 2);
        int leftWidth = Math.Clamp(this.panel.Width * 4 / 10, 360, 540);
        this.left = new Rectangle(this.panel.X + Pad, this.panel.Y + Pad, leftWidth - Pad, this.panel.Height - Pad * 2);
        this.right = new Rectangle(this.left.Right + Pad * 2, this.panel.Y + Pad, this.panel.Right - Pad - (this.left.Right + Pad * 2), this.panel.Height - Pad * 2);
        this.list = new Rectangle(this.right.X, this.right.Y + ButtonHeight + 12, this.right.Width, this.right.Height - ButtonHeight - 12);
    }

    private int VisibleRows => Math.Max(1, this.list.Height / MinRowHeight);
    private int RowHeight => Math.Max(MinRowHeight, this.list.Height / this.VisibleRows);

    private Rectangle SlotArea(int i) => new(this.left.X, this.left.Y + 70 + i * (SlotHeight + Gap), this.left.Width, SlotHeight);
    private int ControlsTop => this.left.Y + 70 + ModConfig.SlotCount * (SlotHeight + Gap) + Gap;
    private Rectangle QualityArea => new(this.left.X, this.ControlsTop, this.left.Width, ButtonHeight);
    private Rectangle AmountArea => new(this.left.X, this.ControlsTop + ButtonHeight + Gap, this.left.Width, ButtonHeight);
    private Rectangle MinusArea => new(this.AmountArea.Right - 176, this.AmountArea.Y + 4, 52, ButtonHeight - 8);
    private Rectangle PlusArea => new(this.AmountArea.Right - 56, this.AmountArea.Y + 4, 52, ButtonHeight - 8);
    private Rectangle ClearArea => new(this.left.X, this.ControlsTop + (ButtonHeight + Gap) * 2, this.left.Width, ButtonHeight);
    private Rectangle DoneArea => new(this.left.X, this.left.Bottom - 56, this.left.Width, 56);
    private Rectangle RowArea(int index) => new(this.list.X, this.list.Y + (index - this.firstRow) * this.RowHeight, this.list.Width - 14, this.RowHeight - Gap);
    private Rectangle UpArea => new(this.right.Right - ButtonHeight * 2 - Gap, this.right.Y, ButtonHeight, ButtonHeight);
    private Rectangle DownArea => new(this.right.Right - ButtonHeight, this.right.Y, ButtonHeight, ButtonHeight);

    private static readonly (Filter Which, string Label)[] Chips =
    {
        (Filter.Fridge, "In fridge"), (Filter.Dishes, "Dishes"), (Filter.Drinks, "Drinks"), (Filter.All, "Everything")
    };

    private Rectangle ChipArea(int index)
    {
        int x = this.right.X;
        for (int i = 0; i < index; i++)
            x += Ui.TextWidth(Chips[i].Label) + 40 + Gap;
        return new Rectangle(x, this.right.Y, Ui.TextWidth(Chips[index].Label) + 40, ButtonHeight);
    }

    /*********
    ** Input
    *********/
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // act when the finger lifts, so a drag can scroll without choosing anything
        if (this.touch.Active)
            return;
        this.touch.Press(x, y);
        this.sawFingerDown = false;
        this.ticksSincePress = 0;
    }

    public override void leftClickHeld(int x, int y)
    {
        if (!this.touch.Active || this.touch.StartX < this.list.X)
            return;
        this.Scroll(this.touch.Move(x, y, this.RowHeight));
    }

    public override void releaseLeftClick(int x, int y)
    {
        this.leftClickHeld(x, y);   // a drag stays a drag even if no movement was reported until now
        this.EndTouch();
    }

    private void EndTouch()
    {
        if (this.touch.Release())
            this.Tap(new Point(this.touch.StartX, this.touch.StartY));
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) { }

    public override void receiveScrollWheelAction(int direction) => this.Scroll(direction > 0 ? -1 : 1);

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.Layout();
        this.Refilter();
    }

    public override void update(GameTime time)
    {
        base.update(time);

        // backup in case the game doesn't report the finger lifting
        if (this.touch.Active)
        {
            this.ticksSincePress++;
            if (this.fingerDown())
                this.sawFingerDown = true;
            else if (this.sawFingerDown || this.ticksSincePress > 30)
                this.EndTouch();
        }
    }

    private void Scroll(int rows) => this.firstRow = TouchScroll.Clamp(this.firstRow + rows, this.shown.Count, this.VisibleRows);

    private void Tap(Point p)
    {
        if (this.DoneArea.Contains(p))
        {
            this.exitThisMenu();
            return;
        }
        for (int i = 0; i < ModConfig.SlotCount; i++)
        {
            if (this.SlotArea(i).Contains(p))
            {
                this.selected = i;
                Game1.playSound("smallSelect");
                return;
            }
        }

        MealSlot slot = this.Current;
        bool filled = slot.ItemId.Length > 0;
        if (filled && this.QualityArea.Contains(p))
        {
            int next = (Array.IndexOf(Qualities.All, slot.Quality) + 1) % Qualities.All.Length;
            slot.Quality = Qualities.All[next];
            Game1.playSound("smallSelect");
        }
        else if (filled && this.MinusArea.Contains(p))
            slot.Amount = Math.Max(1, slot.Amount - 1);
        else if (filled && this.PlusArea.Contains(p))
            slot.Amount = Math.Min(20, slot.Amount + 1);
        else if (filled && this.ClearArea.Contains(p))
        {
            this.Slots[this.selected] = new MealSlot();
            Game1.playSound("trashcan");
        }
        else if (this.UpArea.Contains(p))
            this.Scroll(-this.VisibleRows);
        else if (this.DownArea.Contains(p))
            this.Scroll(this.VisibleRows);
        else
        {
            for (int i = 0; i < Chips.Length; i++)
            {
                if (this.ChipArea(i).Contains(p))
                {
                    this.filter = Chips[i].Which;
                    this.firstRow = 0;
                    this.Refilter();
                    Game1.playSound("smallSelect");
                    return;
                }
            }
            for (int i = this.firstRow; i < Math.Min(this.shown.Count, this.firstRow + this.VisibleRows); i++)
            {
                if (this.RowArea(i).Contains(p) && this.list.Contains(p))
                {
                    this.Choose(this.shown[i]);
                    return;
                }
            }
        }
    }

    private void Choose(Food food)
    {
        // a food already in another slot: show that slot, rather than fetching it twice
        int existing = this.Slots.FindIndex(s => s.ItemId == food.Id);
        if (existing >= 0)
        {
            this.selected = existing;
            Game1.playSound("smallSelect");
            return;
        }
        this.Current.ItemId = food.Id;
        Game1.playSound("coin");
    }

    /// <summary>After the picker closes: save, and go back to the settings menu it was opened from.</summary>
    private void Return()
    {
        if (this.closing)
            return;
        this.closing = true;
        this.save();
        Game1.activeClickableMenu = this.previous;
    }

    /*********
    ** Drawing
    *********/
    public override void draw(SpriteBatch b)
    {
        Ui.Fill(b, new Rectangle(0, 0, this.width, this.height), Color.Black * 0.5f);
        Ui.Panel(b, this.panel);
        this.DrawLeft(b);
        Ui.Fill(b, new Rectangle(this.left.Right + Pad - 2, this.panel.Y + Pad, 4, this.panel.Height - Pad * 2), Theme.Border);
        this.DrawRight(b);
    }

    private static string Detail(MealSlot slot) => $"x{slot.Amount}  -  {Qualities.Describe(slot.Quality)}";

    private void DrawLeft(SpriteBatch b)
    {
        Ui.Text(b, new Rectangle(this.left.X + 6, this.left.Y - 2, this.left.Width, 34), "Morning meal", Theme.Text, bold: true, scale: 1.15f);
        Ui.Text(b, new Rectangle(this.left.X + 6, this.left.Y + 32, this.left.Width, 26), "Moves from your fridge to your bag each morning.", Theme.Muted, scale: 0.82f);

        for (int i = 0; i < ModConfig.SlotCount; i++)
        {
            Rectangle area = this.SlotArea(i);
            MealSlot slot = this.Slots[i];
            bool on = i == this.selected;
            Ui.Card(b, area, on ? Theme.Selected : Theme.Surface, on ? Theme.Accent : Theme.Border);
            if (slot.ItemId.Length == 0)
            {
                Ui.Text(b, new Rectangle(area.X + 20, area.Y + 8, area.Width - 40, 34), $"Slot {i + 1}: empty", Theme.Text, bold: true);
                Ui.Text(b, new Rectangle(area.X + 20, area.Y + 42, area.Width - 40, 28), "Tap a food on the right", Theme.Muted, scale: 0.85f);
                continue;
            }
            Ui.Item(b, this.IconFor(slot.ItemId), area.X + 12, area.Center.Y - 28, 56);
            string name = ItemRegistry.GetData(slot.ItemId)?.DisplayName ?? slot.ItemId;
            Ui.Text(b, new Rectangle(area.X + 80, area.Y + 8, area.Width - 96, 34), name, Theme.Text, bold: true);
            Ui.Text(b, new Rectangle(area.X + 80, area.Y + 42, area.Width - 96, 28), Detail(slot), Theme.Muted, scale: 0.85f);
        }

        MealSlot current = this.Current;
        bool filled = current.ItemId.Length > 0;
        float dim = filled ? 1f : 0.45f;
        var text = filled ? Theme.Text : Theme.Faint;
        Ui.Button(b, this.QualityArea, filled ? $"Quality: {current.Quality}" : "Quality", text: text);

        Rectangle amount = this.AmountArea;
        Ui.Card(b, amount, Theme.Surface);
        Ui.Text(b, new Rectangle(amount.X + 20, amount.Y, 160, amount.Height), "Amount", text, bold: true);
        Ui.Button(b, this.MinusArea, "-", text: text);
        Ui.Text(b, new Rectangle(this.MinusArea.Right, amount.Y, this.PlusArea.X - this.MinusArea.Right, amount.Height), filled ? current.Amount.ToString() : "", Theme.Text, bold: true, center: true);
        Ui.Button(b, this.PlusArea, "+", text: text);
        Ui.Button(b, this.ClearArea, "Clear this slot", text: filled ? Theme.Danger : Theme.Faint);
        _ = dim;

        Ui.Button(b, this.DoneArea, "Done", primary: true);
    }

    private void DrawRight(SpriteBatch b)
    {
        for (int i = 0; i < Chips.Length; i++)
        {
            Rectangle chip = this.ChipArea(i);
            bool on = Chips[i].Which == this.filter;
            Ui.Card(b, chip, on ? Theme.Selected : Theme.Surface, on ? Theme.Accent : Theme.Border);
            Ui.Text(b, chip, Chips[i].Label, Theme.Text, bold: true, center: true);
        }
        Ui.Card(b, this.UpArea, Theme.Surface);
        Ui.IconButton(b, this.UpArea, Icon.Up, Theme.Muted);
        Ui.Card(b, this.DownArea, Theme.Surface);
        Ui.IconButton(b, this.DownArea, Icon.Down, Theme.Muted);

        if (this.shown.Count == 0)
        {
            string empty = this.filter == Filter.Fridge
                ? (Context.IsWorldReady ? "No food in your fridge right now." : "Load a save to see your fridge.")
                : "Nothing here.";
            Ui.Text(b, new Rectangle(this.list.X, this.list.Y + 20, this.list.Width, 40), empty, Theme.Muted, center: true);
            return;
        }

        string chosen = this.Current.ItemId;
        for (int i = this.firstRow; i < Math.Min(this.shown.Count, this.firstRow + this.VisibleRows); i++)
        {
            Food food = this.shown[i];
            Rectangle row = this.RowArea(i);
            bool on = food.Id == chosen;
            bool taken = !on && this.Slots.Any(s => s.ItemId == food.Id);
            Ui.Card(b, row, on ? Theme.Selected : Theme.Surface, on ? Theme.Accent : Theme.Border);
            Ui.Item(b, food.Icon, row.X + 12, row.Center.Y - 28, 56);

            int count = this.inFridge.GetValueOrDefault(food.Id);
            string note = taken ? "in another slot" : count > 0 ? $"{count} in fridge" : "";
            int noteWidth = note.Length > 0 ? Ui.TextWidth(note, 0.82f) + 12 : 0;
            Ui.Text(b, new Rectangle(row.X + 80, row.Y, row.Width - 96 - noteWidth, row.Height), food.Name, Theme.Text, bold: true);
            if (note.Length > 0)
                Ui.Text(b, new Rectangle(row.Right - noteWidth - 12, row.Y, noteWidth, row.Height), note, Theme.Muted, right: true, scale: 0.82f);
        }

        // where you are in a long list
        if (this.shown.Count > this.VisibleRows)
        {
            int track = this.list.Height;
            int bar = Math.Max(24, track * this.VisibleRows / this.shown.Count);
            int top = this.list.Y + (track - bar) * this.firstRow / Math.Max(1, this.shown.Count - this.VisibleRows);
            Ui.Fill(b, new Rectangle(this.list.Right - 6, this.list.Y, 6, track), Theme.Border * 0.6f);
            Ui.Fill(b, new Rectangle(this.list.Right - 6, top, 6, bar), Theme.SlotEdge);
        }
    }
}
