using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Mods;
using StardewValley.Objects;
using SObject = StardewValley.Object;

namespace ChestPocket;

/// <summary>One place items are stored, which can be listed and opened.</summary>
internal class ChestEntry
{
    // the same keys Chests Anywhere uses, so names and groups set there carry over
    private const string SharedPrefix = "Pathoschild.ChestsAnywhere";
    private const string FavoriteKey = "You.ChestPocket/Favorite";

    // Automate's own keys and values ("Allow" is the default and isn't stored)
    private const string AutomateStoreKey = "Pathoschild.Automate/StoreItems";
    private const string AutomateTakeKey = "Pathoschild.Automate/TakeItems";

    private readonly ModDataDictionary data;
    private readonly string prefix, favoriteKey;

    /// <summary>The game object holding the items, to recognise it again.</summary>
    public object Key { get; }
    public GameLocation Location { get; }
    public string Place { get; }
    public string DefaultName { get; }

    public required Func<IList<Item>> GetItems { get; init; }
    public required Action<SpriteBatch, Rectangle, float> DrawIcon { get; init; }
    public required Action Show { get; init; }
    public Func<bool> InUse { get; init; } = () => false;
    public Func<Color?> Tint { get; init; } = () => null;
    public Func<int> Capacity { get; init; } = () => 0;   // 0 = no limit
    public Action? AfterClose { get; init; }
    public bool IsChest { get; init; }
    public Chest? Storage { get; init; }   // set only for chests quick deposit may fill
    public bool CanAutomateStore { get; init; }   // only true when Automate is installed
    public bool CanAutomateTake { get; init; }

    /// <summary>The player's sort number; 0 for none. Lower comes first.</summary>
    public int Order
    {
        get => int.TryParse(this.Read($"{this.prefix}/Order"), out int order) ? order : 0;
        set => this.Write($"{this.prefix}/Order", value > 0 ? value.ToString() : null);
    }

    /// <summary>Whether Automate puts items here: "Allow", "Prefer" or "Disable".</summary>
    public string AutomateStore
    {
        get => this.Read(AutomateStoreKey) ?? "Allow";
        set => this.Write(AutomateStoreKey, value == "Allow" ? null : value);
    }

    /// <summary>Whether Automate takes items from here: "Allow", "Prefer" or "Disable".</summary>
    public string AutomateTake
    {
        get => this.Read(AutomateTakeKey) ?? "Allow";
        set => this.Write(AutomateTakeKey, value == "Allow" ? null : value);
    }

    public ChestEntry(object key, ModDataDictionary data, GameLocation location, string place, string defaultName, string? section = null)
    {
        this.Key = key;
        this.data = data;
        this.prefix = section == null ? SharedPrefix : $"{SharedPrefix}/{section}";
        this.favoriteKey = section == null ? FavoriteKey : $"{FavoriteKey}/{section}";
        this.Location = location;
        this.Place = place;
        this.DefaultName = defaultName;
    }

    public string Name
    {
        get => this.Read($"{this.prefix}/Name") ?? this.DefaultName;
        set => this.Write($"{this.prefix}/Name", value == this.DefaultName ? null : value);
    }

    /// <summary>The sidebar group: the player's own, or the location.</summary>
    public string Group
    {
        get => this.Read($"{this.prefix}/Category") ?? this.Place;
        set => this.Write($"{this.prefix}/Category", value == this.Place ? null : value);
    }

    public bool Favorite
    {
        get => this.Read(this.favoriteKey) != null;
        set => this.Write(this.favoriteKey, value ? "true" : null);
    }

    public bool Hidden
    {
        get => string.Equals(this.Read($"{this.prefix}/IsIgnored"), "true", StringComparison.OrdinalIgnoreCase);
        set => this.Write($"{this.prefix}/IsIgnored", value ? "true" : null);
    }

    public List<Item> Items => this.GetItems().Where(item => item != null).ToList();

    public void Reset()
    {
        foreach (string key in new[] { $"{this.prefix}/Name", $"{this.prefix}/Category", $"{this.prefix}/IsIgnored", $"{this.prefix}/Order", this.favoriteKey })
            this.data.Remove(key);
        if (this.CanAutomateStore)
            this.data.Remove(AutomateStoreKey);
        if (this.CanAutomateTake)
            this.data.Remove(AutomateTakeKey);
    }

    private string? Read(string key) =>
        this.data.TryGetValue(key, out string value) && !string.IsNullOrWhiteSpace(value) ? value : null;

    private void Write(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            this.data.Remove(key);
        else
            this.data[key] = value.Trim();
    }
}

internal static class ChestIndex
{
    private const string AutoGrabberId = "(BC)165";

    /// <summary>Find every place the player stores items, favourites first.</summary>
    public static List<ChestEntry> Find()
    {
        var found = new List<ChestEntry>();
        var names = new Dictionary<string, int>();
        bool junimoAdded = false;

        // number repeats: "Chest", "Chest 2", ...
        string Unique(string place, string name)
        {
            string key = place + "/" + name;
            names[key] = names.TryGetValue(key, out int count) ? count + 1 : 1;
            return names[key] > 1 ? $"{name} {names[key]}" : name;
        }

        Utility.ForEachLocation(location =>
        {
            string place = PlaceName(location);

            // placed objects: chests, auto-grabbers, sprinkler attachments
            foreach (var pair in location.Objects.Pairs)
            {
                SObject obj = pair.Value;
                if (obj is Chest chest)
                {
                    // mini-fridges count even if the game doesn't mark them as player chests
                    if (!chest.playerChest.Value && !(chest.bigCraftable.Value && chest.fridge.Value))
                        continue;

                    // every Junimo chest shares one inventory, so list it once
                    if (chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest)
                    {
                        if (junimoAdded)
                            continue;
                        junimoAdded = true;
                    }
                    found.Add(ForChest(chest, location, place, Unique(place, chest.DisplayName), colorPicker: true));
                }
                else if (obj.QualifiedItemId == AutoGrabberId && obj.heldObject.Value is Chest grabbed)
                    found.Add(ForAutoGrabber(obj, grabbed, location, place, Unique(place, obj.DisplayName)));
                else if (obj.IsSprinkler() && obj.heldObject.Value is SObject attachment)
                {
                    if ((attachment as Chest ?? attachment.heldObject.Value as Chest) is Chest inside)
                        found.Add(ForChest(inside, location, place, Unique(place, obj.DisplayName), colorPicker: false));
                }
            }

            // fridges
            if (location is FarmHouse house && house.GetFridge(true) is Chest houseFridge)
                found.Add(ForChest(houseFridge, location, place, Unique(place, "Fridge"), colorPicker: false));
            else if (location is IslandFarmHouse island && island.visited.Value && island.fridge.Value is Chest islandFridge)
                found.Add(ForChest(islandFridge, location, place, Unique(place, "Fridge"), colorPicker: false));

            // dressers and other storage furniture
            foreach (var furniture in location.furniture)
            {
                if (furniture is not StorageFurniture storage)
                    continue;
                if (storage.QualifiedItemId == "(F)CCFishTank" && location is CommunityCenter)
                    continue;   // temporary bundle fish tank
                found.Add(ForFurniture(storage, location, place, Unique(place, storage.DisplayName)));
            }

            // Junimo huts
            foreach (Building building in location.buildings)
            {
                if (building is JunimoHut hut && hut.GetOutputChest() is Chest output)
                    found.Add(ForHut(hut, output, location, place, Unique(place, "Junimo Hut")));
            }
            return true;
        });

        // every shipping bin is the same bin, so list it once
        found.Add(ForShippingBin(Game1.getFarm()));

        return found
            .OrderByDescending(p => p.Favorite)
            .ThenBy(p => p.Order == 0 ? int.MaxValue : p.Order)
            .ThenBy(p => p.Group, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>The place shown in the list; the player's house gets its own name instead of the Farm's.</summary>
    private static string PlaceName(GameLocation location)
    {
        if (location is Cabin)
            return "Cabin";
        if (location is FarmHouse)
            return "Farmhouse";
        if (location is IslandFarmHouse)
            return "Island Farmhouse";
        return string.IsNullOrWhiteSpace(location.DisplayName) ? location.Name : location.DisplayName;
    }

    private static ChestEntry ForChest(Chest chest, GameLocation location, string place, string name, bool colorPicker)
    {
        Color? Tint() => chest.playerChoiceColor.Value == Color.Black ? null : chest.playerChoiceColor.Value;

        return new ChestEntry(chest, chest.modData, location, place, name)
        {
            IsChest = true,
            // not mini shipping bins (that would sell the items), hoppers or sprinkler attachments
            Storage = chest.SpecialChestType is Chest.SpecialChestTypes.None or Chest.SpecialChestTypes.JunimoChest
                or Chest.SpecialChestTypes.BigChest ? chest : null,
            // Automate adds these tags to the chests it can use
            CanAutomateStore = chest.HasContextTag("automate_storage") && !chest.HasContextTag("automate_storage_take"),
            CanAutomateTake = chest.HasContextTag("automate_storage"),
            GetItems = () => chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),
            Capacity = () => chest.GetActualCapacity(),
            Tint = Tint,
            DrawIcon = (b, area, opacity) =>
            {
                if (Tint() != null)
                    Ui.PaintedChest(b, chest, area, opacity);
                else
                    Ui.BigObject(b, chest, area, opacity);
            },
            InUse = () => Context.IsMultiplayer && chest.GetMutex().IsLocked(),
            // the colour picker only works for a chest in the room you're standing in
            Show = () => ShowGrabMenu(chest, colorPicker && Game1.currentLocation == location)
        };
    }

    private static ChestEntry ForAutoGrabber(SObject grabber, Chest chest, GameLocation location, string place, string name)
    {
        return new ChestEntry(chest, chest.modData, location, place, name)
        {
            CanAutomateStore = chest.HasContextTag("automate_storage") && !chest.HasContextTag("automate_storage_take"),
            CanAutomateTake = chest.HasContextTag("automate_storage"),
            GetItems = () => chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),
            Capacity = () => chest.GetActualCapacity(),
            DrawIcon = (b, area, opacity) => Ui.BigObject(b, grabber, area, opacity),
            InUse = () => Context.IsMultiplayer && chest.GetMutex().IsLocked(),
            Show = () => ShowGrabMenu(chest, colorPicker: false),
            AfterClose = () =>
            {
                // the machine looks full or empty depending on its contents
                chest.clearNulls();
                grabber.showNextIndex.Value = !chest.isEmpty();
            }
        };
    }

    private static ChestEntry ForHut(JunimoHut hut, Chest chest, GameLocation location, string place, string name)
    {
        return new ChestEntry(chest, chest.modData, location, place, name)
        {
            CanAutomateStore = chest.HasContextTag("automate_storage") && !chest.HasContextTag("automate_storage_take"),
            CanAutomateTake = chest.HasContextTag("automate_storage"),
            GetItems = () => chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),
            Capacity = () => chest.GetActualCapacity(),
            DrawIcon = (b, area, opacity) => Ui.Picture(b, hut.texture.Value, hut.getSourceRectForMenu() ?? hut.getSourceRect(), area, opacity),
            InUse = () => Context.IsMultiplayer && chest.GetMutex().IsLocked(),
            Show = () => ShowGrabMenu(chest, colorPicker: false),
            AfterClose = chest.clearNulls
        };
    }

    private static ChestEntry ForFurniture(StorageFurniture furniture, GameLocation location, string place, string name)
    {
        return new ChestEntry(furniture, furniture.modData, location, place, name)
        {
            GetItems = () => furniture.heldItems,
            DrawIcon = (b, area, opacity) => Ui.Item(b, furniture, area.X, area.Y, area.Width, opacity),
            InUse = () => Context.IsMultiplayer && furniture.mutex.IsLocked(),
            Show = furniture.ShowMenu   // the game's own dresser or tank screen
        };
    }

    private static ChestEntry ForShippingBin(Farm farm)
    {
        string place = string.IsNullOrWhiteSpace(farm.DisplayName) ? farm.Name : farm.DisplayName;
        return new ChestEntry(BinMenu.Key, farm.modData, farm, place, "Shipping Bin", section: "shipping-bin")
        {
            GetItems = () => farm.getShippingBin(Game1.player),
            DrawIcon = (b, area, opacity) =>
            {
                if (BinPicture() is Texture2D texture)
                    Ui.Picture(b, texture, texture.Bounds, area, opacity);
                else
                    Ui.Round(b, area, Theme.Raised);
            },
            Show = () => Game1.activeClickableMenu = new BinMenu(farm)
        };
    }

    private static Texture2D? binPicture;
    private static bool binPictureTried;

    private static Texture2D? BinPicture()
    {
        if (!binPictureTried)
        {
            binPictureTried = true;
            try
            {
                binPicture = Game1.content.Load<Texture2D>("Buildings/Shipping Bin");
            }
            catch (Exception)
            {
                // only the row's picture is missing
            }
        }
        return binPicture;
    }

    /// <summary>Open the game's own chest screen. Android handles item moves itself when given the menu this way.</summary>
    private static void ShowGrabMenu(Chest chest, bool colorPicker)
    {
        var menu = new ItemGrabMenu(
            inventory: chest.GetItemsForPlayer(Game1.player.UniqueMultiplayerID),
            reverseGrab: true,
            showReceivingMenu: true,
            highlightFunction: InventoryMenu.highlightAllItems,
            behaviorOnItemSelectFunction: null,
            message: null,
            behaviorOnItemGrab: null,
            canBeExitedWithKey: true,
            showOrganizeButton: true,
            source: ItemGrabMenu.source_chest,
            sourceItem: chest,
            context: chest
        );
        if (!colorPicker)
        {
            menu.chestColorPicker = null;
            menu.colorPickerToggleButton = null;
        }
        Game1.activeClickableMenu = menu;
    }
}
