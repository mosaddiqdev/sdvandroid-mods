using System;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.GameData;

namespace GhostFriend;

/// <summary>Adds the Hooded Spirit trinket (a data entry plus an effect class, the way the game's own trinkets work). A small ghost
/// floats beside the farmer while it is worn. One is given for free the first day.</summary>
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
            e.LoadFrom(() => Pixels.Make(GhostArt.Icon, 16, 16), AssetLoadPriority.Exclusive);
        }
        else if (e.NameWithoutLocale.IsEquivalentTo("Data/Trinkets"))
        {
            e.Edit(asset =>
            {
                asset.AsDictionary<string, TrinketData>().Data[TrinketId] = new TrinketData
                {
                    DisplayName = "Hooded Spirit",
                    Description = "A small spirit in a pale hood. It floats beside you and keeps you company.",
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
                Game1.addHUDMessage(new HUDMessage("A Hooded Spirit trinket was added to your backpack.") { noIcon = true });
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
            return new Ghost(Pixels.Make(GhostArt.Sheet, GhostArt.SheetWidth, GhostArt.SheetHeight));
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not build the ghost: " + ex.Message, LogLevel.Warn);
            return null;
        }
    }
}
