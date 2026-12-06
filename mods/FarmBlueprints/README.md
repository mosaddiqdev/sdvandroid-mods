# Farm Blueprints 1.0.0

Plan a build on an empty farm, then see it on your real farm and know what to gather. Works the same on PC and on a phone.

## How it works
1. **Design.** Tap the small wood button on the game screen, then **Design new**. You are taken to a practice copy of your farm map with nothing on it: no crops, trees, rocks, animals or people. The clock stays still. Tap **Items** to get any placeable item for free (crafting items, furniture, floors, fences, saplings and other objects). Place and remove them the normal way, with your tools. Tap **Build** to pick any building and tap a tile to place it; tap **Remove** and then a building to take it away.
2. **Save.** Tap **Done**, give it a name, **Save blueprint and leave**. You are put back where you were, and every free item is taken out of your bag.
3. **See it.** Open the wood button, pick a blueprint, **Show on map**. A see-through copy appears where you built it. Blue corners are empty spots, red tiles are spots where something else stands, and anything already in place is hidden. The bar at the top moves the copy by one tile with `<` `^` `v` `>`, shows how many pieces are done, and opens **Materials**.
4. **Gather.** **Materials** lists every item and building cost, how many you have in your bag and chests, and what is missing.

The practice farm is never saved with your game. Blueprints are small JSON files in this mod's `blueprints` folder; copy one to share it.

## What a blueprint remembers
Objects and craftables (including fences), furniture (with its turn), floors and paths, trees and fruit trees, buildings (with their look). It does not remember crops, soil, grass, chest contents, machine contents or animals.

## Limits
* Furniture that the game only lets you place indoors can't be placed on the practice farm either.
* Fences in the see-through copy don't join up with each other.
* The copy is drawn where you were when you chose **Show on map**, at the same tiles you built on.
* Not tested on a real phone yet.

## Settings
With Generic Mod Config Menu: button on/off, open key, how solid the copy is, show finished pieces, button position, size and strength.
