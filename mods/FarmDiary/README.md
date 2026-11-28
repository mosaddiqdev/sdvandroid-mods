# Farm Diary 1.0.0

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
On/off, how often, large picture (up to 2048px) or the game button's smaller size, and the saved message.

The picture uses the game's own screenshot, which leaves out its toolbar and menus. Another mod which draws on the
screen could still show up in it.
