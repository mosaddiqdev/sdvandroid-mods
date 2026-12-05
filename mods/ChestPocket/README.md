# Chest Pocket 1.19.1

Open your storage from anywhere, with screens made for touch.
Build: see the repository README. Remove or disable Chests Anywhere so the two don't both appear.

## Use
- Press **P** (change it in Generic Mod Config Menu). It opens the last one you used, or a chest nearby. Press again to close.
  The screen storage button opens the list instead. Each can be switched in Generic Mod Config Menu
  ("Open key shows" and "Storage button shows"). In the list, the chest you used last is the top row, highlighted.
  On a phone without a keyboard, add a P key with Custom Keys, or turn on the screen icon.
- On a chest screen, tap the chest button below the close button to see everything.
- Optional chest icon on the game screen: turn on "Show storage button" in Generic Mod Config Menu (off by default).
- Left column: All, Favorites, then places or your own groups. Drag to scroll.
- Painted chests show their colour on the chest, its tile and the row's edge.
- Star: tap to favorite (listed first). Solid gold = favorite, outline = not. Edit: name, group, favorite, hide, reset.
- Search finds items by name or kind ("fish", "seed"), and storage by name, place or group. Words can be in any order,
  small typos are forgiven, and it shows how many you have in each place.
- Names, groups and hidden settings from Chests Anywhere are reused.

## Look
The screens use the game's own pieces: its button box for buttons, rows, the search box and toggles (gold for the chosen one, or the last one used when Last chest on top is on), its pixel font for the title, and its scrollbar for the list. Not tested on a phone yet.

## List scrolling
The chest list scrolls smoothly with your finger and keeps gliding after a flick. The list stays in one steady order and keeps its scroll position when you reopen it. If you want the chest you used last to jump to the top (and show in gold), turn on **Last chest on top** in Generic Mod Config Menu or `config.json` (`LastChestFirst`). Not tested on a phone yet.

## How painted chests look
In Generic Mod Config Menu, **Painted chests look**: **Tinted row** (the whole row takes the paint colour, as before), **Coloured edge** (a normal row with a thin edge in the paint colour) or **Plain** (no colour).

## Lock bag slots
A padlock button sits under the close button on the bag screen and on chest screens. Tap it (it gets a gold edge), then tap the bag slots you want to lock; a small padlock shows on each. Tap the padlock button again when done.

What is in a locked slot stays put: **Organize** sorts everything around it, the game's **add to existing stacks** button skips it, and **Quick Stash** never takes from it. Locks are saved per save file. Pick how locked slots look with **Locked slot look**: **Padlock** (a small padlock in the corner, the default), **Border** (a gold edge), **Border and padlock**, or **Dim and padlock**. Turn the button off in Generic Mod Config Menu (**Show lock button**), or move it with the two **Lock button** sliders. Not tested on a phone yet.

## Screen buttons
- **Quick Stash** (a Junimo holding a chest, shown by default): tap it to stash.
- **Craft** (a workbench, off by default): tap it to open crafting. With "Craft from chests" on, your chests count too.
- **Storage** (a chest, off by default): tap it for the storage list.
- **To arrange them:** in Generic Mod Config Menu, tap **Arrange** next to "Button layout" (with your save loaded).
  Drag a button to move it; tap one to change its **Size** and **Opacity**. This includes the button shown on chest
  screens ("In chests"). **Done** saves, **Reset** puts everything back. The toolbar stays on screen while you arrange;
  with Custom Keys 0.9.4 or later your keys do too.

## Craft from chests

Crafting and cooking use items from your chests and fridge as well as your bag. Turn it off in Generic Mod Config Menu ("Craft from chests"), or choose "Craft from": **This place** (chests in the room you are in) or **Everywhere**. Chests you hid, and chests another player has open, are skipped.

Crafting stays smooth with many chests: the screen remembers the chest contents for a fraction of a second instead of re-counting them on every frame. The game's amount slider also counts the chests, so it shows when your ingredients are in them.

## Quick Stash
Press **Q** (change it in Generic Mod Config Menu; on a phone, add the key with Custom Keys). Bag items move into
chests which **already hold the same item**. You can also press it on the bag screen.

When several chests hold it, they're filled in this order: same quality first, then favorites, then your order number,
then the chest with the most of that item, then this place and the nearest. A full chest passes the rest to the next
one; what fits nowhere stays in the bag.

- Never moved: tools and weapons, quest and special items, and anything no chest holds.
- Different colours of the same flower count as one item. Wines, roe and other flavoured goods stay with their own kind.
- When nothing moves, the message says why, and the SMAPI log lists every item which stayed.
- **Keep what I'm holding**: off by default.
- Never used: the shipping bin, mini shipping bins, dressers, auto-grabbers, Junimo huts, hoppers, hidden chests, and
  (co-op) chests another player has open. Chests, fridges, big chests and Junimo chests are used.
- **Stash into**: This place (default) or Everywhere.
- **Mix qualities**: on by default.
- **Keep my toolbar**: off by default.
- To keep one chest out of it, hide that chest in the edit screen. The SMAPI log lists where each item went.

## Button positions are kept
Where you put the buttons (and which ones are shown) is also saved in SMAPI's own data folder, not only in the mod's config.json. If you remove the mod to install a new version, the buttons come back where they were.

## Edit screen
Name, group, order (lower numbers are listed first, after favorites), favorite, hidden and reset.

With the Automate mod installed, chests also get "put items in" and "take items out": Yes, First (use this chest before
others) or Never. They are saved the way Automate and Chests Anywhere save them. Automate picks up a change the next
day, or when a machine or chest is added to or removed from that group.

## What's listed
Chests (all kinds, including mini shipping bins and Junimo chests), fridges, dressers and other storage
furniture, auto-grabbers, Junimo huts, sprinkler attachments that hold items, and the shipping bin.

Shipping bin screen: your bag on the left, the bin on the right (newest first). Tap a bag item to ship the whole stack;
tap a bin item to take it back. The top shows roughly what you'll earn tonight.

The screen icons, the P key and the Q key are off during cutscenes, festivals and night events.

In single player, time stays still while the list or a storage screen is open. In co-op it keeps running, the same as
with any chest. If something moves the clock anyway, the SMAPI log gets a warning starting "The clock moved while".

Made for single player.

## Replant after picking

Pick a ripe crop by hand while holding seeds, and one seed is planted on the same soil. Ground soil only (not garden pots). Turn it off in Generic Mod Config Menu ("Replant after picking").

## Farmhouse and fridges

Your house has its own "Farmhouse" group in the list, with the fridge and any mini-fridges inside it.
