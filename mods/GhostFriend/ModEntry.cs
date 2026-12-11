using System;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;
using StardewValley.Internal;

namespace GhostFriend;

/// <summary>Adds the Hooded Lantern trinket (a data entry plus an effect class, the way the game's own trinkets work). A small hooded
/// spirit lives in it: it floats beside the farmer while the trinket is worn, carries a light, fetches things and speeds the farmer up.
/// One is given for free the first day.</summary>
public class ModEntry : Mod
{
    private const string TrinketId = "You.GhostFriend_HoodedSpirit";
    private const string IconAsset = "Mods/You.GhostFriend/Icon";
    private const string GiftKey = "You.GhostFriend/Gift";
    private const string SlotKey = "You.GhostFriend/SlotFromMod";
    private const string SlotStat = "trinketSlots";   // the game stores the number of trinket slots here (Combat Mastery sets it to 1)

    private ModConfig config = new();

    private Ghost? ghost;
    private bool ghostTried;

    public override void Entry(IModHelper helper)
    {
        this.config = helper.ReadConfig<ModConfig>();
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.CheckSlot();
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.UpdateTicked += (_, _) =>
        {
            if (Game1.ticks % 300 == 0)
                this.CheckSlot();
            this.ghost ??= this.LoadGhost();
            this.ghost?.Update();
        };
        helper.Events.Display.RenderedWorld += (_, e) => this.ghost?.Draw(e.SpriteBatch);
    }

    private void OnAssetRequested(object? sender, AssetRequestedEventArgs e)
    {
        if (e.NameWithoutLocale.IsEquivalentTo(IconAsset))
        {
            e.LoadFrom(() => Pixels.Make(GhostArt.Icons, GhostArt.IconWidth, GhostArt.IconHeight), AssetLoadPriority.Exclusive);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Trinkets"))
        {
            e.Edit(asset =>
            {
                asset.AsDictionary<string, TrinketData>().Data[TrinketId] = new TrinketData
                {
                    DisplayName = "Hooded Lantern",
                    Description = "A lantern under a pale hood, home to a small spirit. It lights your way, fetches what lies nearby and keeps your feet light. Level {0}: +{1} speed, fetches from {2} tiles away every {3} seconds.",
                    Texture = IconAsset,
                    SheetIndex = 0,
                    TrinketEffectClass = "GhostFriend.GhostEffect, GhostFriend",
                    DropsNaturally = false,
                    CanBeReforged = false
                };
            });
        }
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs e)
    {
        this.CheckSlot();
        Farmer p = Game1.player;
        if (p.modData.ContainsKey(GiftKey))
            return;
        try
        {
            Item trinket = ItemRegistry.Create("(TR)" + TrinketId);
            if (p.addItemToInventoryBool(trinket))
            {
                p.modData[GiftKey] = "1";
                Game1.addHUDMessage(new HUDMessage("A Hooded Lantern trinket was added to your backpack.") { noIcon = true });
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not give the trinket: " + ex.Message, LogLevel.Warn);
        }
    }

    /// <summary>Takes every Hooded Lantern out of the game: worn, in the bag and in any chest.</summary>
    private void RemoveAll(Farmer p)
    {
        int n = 0;
        for (int i = p.trinketItems.Count - 1; i >= 0; i--)
        {
            var t = p.trinketItems[i];
            if (t != null && t.ItemId == TrinketId)
            {
                t.onUnequip(p);
                p.trinketItems.RemoveAt(i);
                n++;
            }
        }
        Utility.ForEachItemContext((in ForEachItemContext c) =>
        {
            if (c.Item is Item it && it.ItemId == TrinketId)
            {
                c.RemoveItem();
                n++;
            }
            return true;
        });
        if (n > 0)
            this.Monitor.Log($"Removed {n} Hooded Lantern trinket(s). You can remove the mod now.", LogLevel.Info);
    }

    /// <summary>Debug option: one trinket slot without the mastery reward. It sets the same stat the game sets, and takes it away again
    /// when the option is turned off (only if this mod was the one that gave it).</summary>
    private void CheckSlot()
    {
        if (!Context.IsWorldReady)
            return;
        try
        {
            Farmer p = Game1.player;
            uint slots = p.stats.Get(SlotStat);
            if (this.config.RemoveEverythingBeforeUninstall)
            {
                this.RemoveAll(p);
                if (p.modData.ContainsKey(SlotKey))
                {
                    if (slots == 1)
                        p.stats.Set(SlotStat, 0u);
                    p.modData.Remove(SlotKey);
                }
                p.modData.Remove(GiftKey);
            }
            else if (this.config.DebugTrinketSlot)
            {
                if (slots < 1)
                {
                    p.stats.Set(SlotStat, 1u);
                    p.modData[SlotKey] = "1";
                }
            }
            else if (p.modData.ContainsKey(SlotKey))
            {
                if (slots == 1 && p.trinketItems.Count == 0 || slots == 1 && p.trinketItems.Count > 0 && p.trinketItems[0] == null)
                    p.stats.Set(SlotStat, 0u);
                p.modData.Remove(SlotKey);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Trinket slot check failed: " + ex.Message, LogLevel.Warn);
        }
    }

    private Ghost? LoadGhost()
    {
        if (this.ghostTried || !Context.IsWorldReady)
            return null;
        this.ghostTried = true;
        try
        {
            return new Ghost(Pixels.Make(GhostArt.Sheet, GhostArt.SheetWidth, GhostArt.SheetHeight), text => this.Monitor.Log(text, LogLevel.Warn));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not build the ghost: " + ex.Message, LogLevel.Warn);
            return null;
        }
    }
}
