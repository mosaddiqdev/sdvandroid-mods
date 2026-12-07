# Builder View 1.2.2

For planning your farm. Tap the button (a viewfinder over a tile grid) to open one panel on the left. Every choice shows all its options at once; the selected one is the light one. They change only how things look; the real time, season, weather and animals' needs are not changed.

**Look**
- **Time**: Auto, Day, Night. The light stays there all day while the clock runs normally.
- **Season**: Auto, Spring, Summer, Fall, Winter. Shows the place you are in (outdoors) in that season.
- **Weather**: Auto, Sun, Rain, Snow, for the place you are in (outdoors).

**View**
- **Zoom - / + / Fit**: zoom out past the game's limit. The game draws the world into one picture as big as the screen divided by the zoom, so zooming out needs a bigger picture and more memory. The mod asks your graphics chip for its largest picture size and also uses the setting "Zoom-out picture size" (default 8192, about 120 MB on a wide phone screen; allowed 4096 to 16384). If the game closes by itself after zooming out, lower it. The limit in use is written in the SMAPI log when you load a save ("Zoom out limit"). Fit shows the whole map. The number is the current zoom.
- **Tile grid**: lines on the map. Every 5th is stronger, every 10th has its x,y number.
- **Free camera**: the view leaves the player and moves with your finger. Switch it off to go back.

**Animals**
- **Keep animals inside**: sends every animal which is outside back into its barn or coop, and keeps them there until you switch it off (remembered between sessions). They do not go out to eat grass meanwhile.

**Button and key**: the button can be turned off in the settings (GMCM); then one key opens and closes the panel. The default key is B, which the game does not use (it uses A C D E F M S T V W X Y, Tab, Esc, Shift, 0-9, - = and /). You can change it. The key is ignored while you type in chat or a text box, and it also brings the screen back after Clean view.

**Clean view** hides the game's buttons and this panel for a screenshot. Tap the top-left corner to bring them back.

Time, Season, Weather, Grid and Clean go back to normal when you sleep. The camera stops when you change place.

## Settings (GMCM)
Button, open key, furthest zoom out (default 20%), grid strength, keep animals inside, and the button's place, size and strength.

## Not tested on a phone yet
Animals stay inside means they do not go out to eat grass, so they will not get the grass friendship bonus while it is on.

Everything here is from reading the game's code. Please watch for: very low zoom being slow or glitchy on weak phones, the camera drag, the season look refreshing the ground after a change, lamps at night, rain and snow drawing, and animals really staying in. While a season or weather look is on, fishing, forage and animals going out on that map follow it too.
