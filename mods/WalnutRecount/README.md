# Walnut Tracker 2.2.0

Every golden walnut source in one list, with how many you have and a tick when it is done. Also fixes a wrong walnut count and can
give free walnuts.

## The tracker

Tap the **list button** on the game screen (it shows once you have found a golden walnut), or set a key in Generic Mod Config Menu.

- Sources are grouped by area: Anywhere, East Island, West Island, North Island, Volcano, South Island.
- Each row shows `found/total` and a tick box which fills in by itself when you have them all.
- Tap a row with a small arrow (Gourmand frog, dig spots, hidden bushes, the dungeon...) to see each spot, found or not.
- **Missing only** hides everything you have finished.
- **Recount** fixes the game's own counter. If the counter and the list disagree, the screen tells you.
- The list is read from the game's own record of what you have found (the same record Leo's parrot uses for its hints), so it
  updates by itself, and in co-op it counts the whole team. It adds up to 130.

Bushes and dig spots are named by their tile (for example "Bush at tile 104, 3") because that is how the game knows them.

## The other buttons

- **Tick button**: recount golden walnuts (the game's `/recountnuts`).
- **Plus button**: gives free golden walnuts to spend (host only). A recount keeps them.

All three stack under each other; move, resize or hide them in Generic Mod Config Menu.

## Markers (off by default)
Turn on **Mark unfound walnuts** in GMCM, press the optional **Marker key**, or tap the **Markers** chip in the tracker. Bushes and dig spots which still hold a walnut get a pulsing gold ring and a floating walnut when you are within **Marker range** tiles (0 = the whole place). Puzzles and quests are not marked. Not tested on a phone yet.

## Good to know

- Only the host can recount or add walnuts in co-op.
- Not tested on a phone yet.
