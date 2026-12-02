# Path Guide 1.0.0

Press a key to see the tiles villagers walk on today. Put your chests, crops and fences somewhere else.

## Use it

- Press **N** (change it in Generic Mod Config Menu, or press it with Custom Keys). Press again to hide.
- **Amber** tiles: a villager walks here today. The **redder** a tile, the more villagers use it.
- **Blue** tiles: villagers walked here on an earlier day, but not today. Often it is a path you blocked.
- It shows the place you are standing in, and updates as you walk around and as the day goes on.

## How it works

Every morning the game works out each villager's whole day: where they go, and which tiles they step on. Path Guide reads
those routes, so the tiles are what the game really uses, not a guess.

The game plans routes around whatever is on the ground that morning. So:

- Something you place **before morning**: villagers walk around it, or sometimes stay home. Today's path then hides the way they
  used to go, which is why earlier paths stay on the guide in blue.
- Something you place **during the day**, on an amber tile, can block a villager who is on their way.

## Settings

- **Show or hide paths**: the key.
- **Colour strength**: 10 to 90%.
- **Remember paths (days)**: how long blue tiles stay (default 28; 0 = only today). Saved with your save file.

## Not tested on a phone yet

Villagers who walk between places are drawn only when the game's route lines up with its list of places; a route that
doesn't is skipped rather than drawn in the wrong place.
