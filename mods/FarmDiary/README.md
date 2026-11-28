# Farm Diary 1.1.0

Takes a picture of your whole farm so you can see how it changes. Only the farm: not the house, town or anywhere else.

## When
The first time you are on the farm and free (about a second after arriving) each day, or each week, 2 weeks or season.
Cutscenes and festivals are skipped. Saving in town, quitting and coming back doesn't take a second one.
A day on which you never step onto the farm has no photo.

## Where
In the game's screenshot folder (on phones usually `Pictures/StardewValley`; the SMAPI log shows the full path):

    FarmDiary/<farm name>_<save number>/Y01-1-Spring-05.png

Names sort by date: year, season number, season, day.

## Settings (Generic Mod Config Menu)
On/off, how often, hiding mods' drawings, large picture (up to 2048px) or the game button's smaller size, and the saved message.

## No mod buttons or overlays
The game's screenshot leaves out its own toolbar and menus. Mods' drawing is also switched off for the moment of the
photo (setting "Hide other mods' drawings"). A mod which changes the game's own drawing code can still show up.
Things the game itself draws on the farm, like "ready" bubbles over machines, and your farmer, are part of the picture.
