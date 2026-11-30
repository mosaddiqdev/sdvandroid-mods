# Chest Pocket 1.9.0

Open your storage from anywhere, with screens made for touch.
Build: see the repository README. Remove or disable Chests Anywhere so the two don't both appear.

## Use
- Press **P** (change it in Generic Mod Config Menu). It opens the last one you used, or a chest nearby. Press again to close.
  On a phone without a keyboard, add a P key with Custom Keys, or turn on the screen icon.
- On a chest screen, tap the chest button below the close button to see everything.
- Optional chest icon on the game screen: turn on "Chest icon on game screen" in Generic Mod Config Menu (off by default).
- Left column: All, Favorites, then places or your own groups. Drag to scroll.
- Painted chests show their colour on the chest, its tile and the row's edge.
- Star: tap to favorite (listed first). Solid gold = favorite, outline = not. Edit: name, group, favorite, hide, reset.
- Search finds items by name or kind ("fish", "seed"), and storage by name, place or group. Words can be in any order,
  small typos are forgiven, and it shows how many you have in each place.
- Names, groups and hidden settings from Chests Anywhere are reused.

## Screen icons
- **Orange Junimo** (on by default): tap it for quick deposit.
- **Chest** (off by default): tap it for the chest list.
- **To move buttons:** in Generic Mod Config Menu, tap **Edit** next to "Move buttons" (with your save loaded). Drag the
  two screen icons and the button used on chest screens, then tap **Done**. **Reset** puts them back.
- Both screen icons can be turned on or off in Generic Mod Config Menu.

## Quick deposit
Press **Q** (change it in Generic Mod Config Menu; on a phone, add the key with Custom Keys). Bag items move into
chests which **already hold the same item**. You can also press it on the bag screen.

When several chests hold it, they're filled in this order: same quality first, then favorites, then your order number,
then the chest with the most of that item, then this place and the nearest. A full chest passes the rest to the next
one; what fits nowhere stays in the bag.

- Never moved: tools and weapons, the item in your hand, quest and special items, and anything no chest holds.
- Never used: the shipping bin, mini shipping bins, dressers, auto-grabbers, Junimo huts, hoppers, hidden chests, and
  (co-op) chests another player has open. Chests, fridges, big chests and Junimo chests are used.
- **Quick deposit into chests**: This place (default) or Everywhere.
- **Deposit any quality together**: on by default.
- **Never deposit the first row**: off by default.
- To keep one chest out of it, hide that chest in the edit screen. The SMAPI log lists where each item went.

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
