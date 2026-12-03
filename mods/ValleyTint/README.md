# Valley Tint 1.3.0

Recolours the outdoor world: ground, paths, the town and beach, grass, tilled soil, trees and bushes.

One look only: the game's own colours, with the loudest greens and the brightest whites calmed. Pale colours barely change and no
hue is moved, so the game keeps its feel. It works by changing the colours of the game's own pictures when they load, so no
artwork is included and nothing is copied from any recolour mod.

It is done while the game starts (while the SMAPI console is showing) and again when a save is loaded, so nothing is left to do while you play.

In Generic Mod Config Menu:

- **Recolour the world**: off gives the game's own colours back.
- **Strength**: 0 is the game's colours, 100 is the full look.
- **Say what was recoloured**: a message when the first day starts.

**To see that it works:** the SMAPI log has the lines "Valley Tint is ON", then "Valley Tint recoloured ..." for each picture, then a summary
("game launch: N pictures recoloured ..."). If it says OFF or no picture lines appear, it is not being applied.

It only changes the pictures named above, so other recolours which replace the same pictures can clash. Use one at a time.
Not tested on a phone yet.
