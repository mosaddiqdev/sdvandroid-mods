# Cozy Campfire

Tap a campfire (stand within 2 tiles) and the game's own question box asks if you want to rest.

| | Day | Night (after 6 pm), rain, snow or winter |
|---|---|---|
| Energy back | 20% of your most | 30% |
| Health back | 10% of your most | 15% |

- A rest takes 30 minutes of game time and fades the screen like the game does.
- **2 rests a day**, all campfires together (not per campfire), so it helps but never replaces food. A Salad gives about 40% energy for comparison.
- A campfire with rests left has **a log seat for each rest** and a warm glow on the ground. After the second rest the seats and glow are gone and it is the game's plain campfire again.
- The question box also has **Pick up the campfire**, because a tap would otherwise swing your tool at it.
- Not allowed when it is too late (the rest would pass 2:00 am) or when you are already full.

Numbers can be changed in `config.json` after the first run: `RestsPerDay`, `EnergyPercent`, `HealthPercent`, `ColdEnergyPercent`, `ColdHealthPercent`, `RestMinutes`.

Not tested on a phone. The seats and glow were drawn without seeing the game's campfire picture, so tell me if the style is off.

## Getting the game's campfire picture (1.1.0)
Each time a save loads, the mod saves the game's campfire pictures into `Download/CozyCampfire/` (and also into the mod's `Dump` folder): the 16x32 frame, an 8x enlarged copy, the frames next to it, the whole Craftables sheet, and `info.txt`. Set `DumpCampfireArt` to false in `config.json` when you have them. `ShowExtraLook` false hides the log seats and glow.
