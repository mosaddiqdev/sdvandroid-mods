using System;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;

namespace GhostFriend;

/// <summary>Adds the Hooded Lantern trinket (a data entry plus an effect class, the way the game's own trinkets work). A small hooded
/// spirit lives in it: it floats beside the farmer while the trinket is worn, carries a light, fetches things and speeds the farmer up.
/// One is given for free the first day.</summary>
public class ModEntry : Mod
{
    private const string TrinketId = "You.GhostFriend_HoodedSpirit";
    private const string IconAsset = "Mods/You.GhostFriend/Icon";
    private const string GiftKey = "You.GhostFriend/Gift";

    private Ghost? ghost;
    private bool ghostTried;

    public override void Entry(IModHelper helper)
    {
        helper.Events.Content.AssetRequested += this.OnAssetRequested;
        helper.Events.GameLoop.DayStarted += this.OnDayStarted;
        helper.Events.GameLoop.UpdateTicked += (_, _) =>
        {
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
