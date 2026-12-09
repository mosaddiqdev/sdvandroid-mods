# Autopilot

One tap and it walks, mines, chops, waters and fights on its own until you stop it.

In the mines, tapping every rock and walking to it again and again is tiring on a phone. Tap one button and the farmer does the rounds.

- Walks to each ore, gem, geode and boulder and mines it.
- Looks at the whole floor, not just near you, and takes the cheapest thing to reach first (forage and ore, then gems, crates, boulders).
- Breaks anything that blocks the path.
- Eat when low: eats when health or energy falls to 1%, 5% or 25% (your choice), before the farmer is exhausted at 0 energy. Can be switched off.
- Fights monsters that come close with your best sword. Flying ones are waited for, walking ones are walked to. Switch off in the panel to make it wait for you instead.
- Crates and barrels are broken with a sword.
- Optional: crates and barrels, forage, plain stone, and taking the ladder down when done. In the Skull Cavern it jumps down shafts (several floors at once) when it can.
- Stops by itself at a time you pick (default 1 AM, can be switched off), with a full backpack, with no food when low, or when you touch the joystick or any button.
- Pauses while a monster is close.

Farm work, anywhere (the farm, the mountains, the mines):
- Chop trees: grown trees only. It never touches trees with a tapper, mystic trees, young trees, fruit trees, or the Town's trees (the game does not allow those).
- Stumps, logs and twigs: tree stumps and the large stumps and hollow logs.
- Water crops: waters dry crops and garden pots, and refills the can at water by itself. Crops that are already watered, dead, or need no water are skipped.

Mine tasks work in any location too (a boulder or stone on the farm, say). Giant crops are left alone. You need the matching tool in your backpack: pickaxe, axe or watering can.

Tap the pickaxe button to open the panel, then Start mining. Tap the button again (it shows a stop square) to stop. Keyboard: N. Settings are also in Generic Mod Config Menu.

Not tested on a phone yet.

## Order of work (v1.8.0)
1. Everything you switched on: ores, gems, boulders, crates, forage and crystals, trees, stumps, watering.
2. Monsters, if **Hunt monsters when done** is on (it walks to each one and fights it).
3. Only then, if **Take the ladder when done** is on: the shaft or ladder if one is showing; if not, every stone and rock is broken (nearest first) until one shows up. This comes last because the way down is often under an ore or rock that was broken anyway.

**Forage and crystals** also picks up what the caves leave on the floor: quartz, earth crystals, frozen tears, fire quartz, mushrooms, dinosaur eggs.

## Keys
- **K** starts Autopilot at once with your saved settings, or stops it.
- **N** opens the panel (or stops it while it works).
- Both can be changed in Generic Mod Config Menu. The on-screen button is off by default; turn it on in the Safety page.
