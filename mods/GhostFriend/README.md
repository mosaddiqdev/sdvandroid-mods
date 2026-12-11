# Hooded Lantern

Adds a trinket, the **Hooded Lantern**: a lantern under a pale hood, home to a small spirit. Put it in a trinket slot (you need the
slot from Combat Mastery). You get one free the first day after installing.

While it is worn:

- **Spirit** floats above and behind you, wearing brass headphones. It blinks, dashes, looks alert when a monster is near and dozes off when you stand still. When a real song is playing (not rain, ocean or the caves' ambient tracks) it nods along and sends up little notes.
- **Lantern Glow**: it carries a light that grows with the trinket's level.
- **Light Step**: +0.5 to +1.25 speed, by level (a coffee gives +1).
- **Spirit Hand**: every few seconds it goes to fetch something lying nearby outside your pickup reach (a dropped item or a piece of
  forage) and brings it to you.

Level (1 to 4) and hood colour (Pale, Dusk, Ember) come from the trinket's seed, so they change when it is reforged at the anvil.

| Level | Speed | Fetch range | Fetch every |
|---|---|---|---|
| 1 | +0.5 | 5 tiles | 6 s |
| 2 | +0.75 | 6 tiles | 5 s |
| 3 | +1.0 | 7 tiles | 4 s |
| 4 | +1.25 | 8 tiles | 3 s |

Everything is untested on a phone: a green build only means it compiles.

The art is built into the mod (`GhostArt.cs`); the sources are in `art/` (`hooded-lantern-spirit.png`, `hooded-lantern-icons.png`).

## Debug trinket slot

`config.json` has `DebugTrinketSlot` (on by default for now). It gives one trinket slot even without the Combat Mastery reward, by
setting the same stat the game sets. Set it to `false` to take the slot back (only if this mod gave it). Remove it before real play.

## Removing the mod

A mod cannot clean up after it is gone. Before you delete it: open `config.json`, set `"RemoveEverythingBeforeUninstall": true`, load your save once (the SMAPI log says "Removed ... Hooded Lantern"), then remove the mod.
