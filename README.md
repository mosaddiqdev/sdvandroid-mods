# Stardew Valley Android mods

SMAPI mods for Stardew Valley 1.6.15 on Android.

| Folder | Mod | What it does |
|---|---|---|
| `mods/ChestPocket` | Chest Pocket | Open chests, fridge, dressers, huts and the shipping bin from anywhere; stash your haul into matching chests with one tap; craft and cook from your chests |
| `mods/FairKiln` | Fair Kiln | The charcoal kiln turns 1 wood into 1 coal (both amounts adjustable) |
| `mods/EasyTouch` | Easy Touch | Tap for item details, split stacks, double tap to move, +/- amount buttons, 12 slot toolbar |
| `mods/ScytheHarvest` | Scythe Harvest | One scythe swing harvests all ripe crops it reaches; pick a crop while holding seeds to replant |
| `mods/MorningMeal` | Morning Meal | Foods you pick move from your fridge into your bag every morning |
| `mods/PathGuide` | Path Guide | A key shows the tiles villagers walk on, so you know where not to place things |
| `mods/RangeGuide` | Range Guide | A key shows how far sprinklers, scarecrows, bee houses and Junimo huts reach; each can be switched on or off |
| `mods/AllSeasonSeeds` | All Season Seeds | Pierre sells every season's seeds on the days you choose (1 day per season by default) |
| `mods/TrinketSpeed` | Trinket Speed | Wearing any trinket gives +1 speed (like coffee) |
| `mods/ValleyTint` | Valley Tint | Recolours the outdoor world (Earthy, Soft, Vibrant, Dusk) by shifting the game's own colours |
| `mods/TailorPreview` | Tailor Preview | See sewing machine results on your character first, and what it takes to make them |
| `mods/BuilderView` | Builder View | Tile grid, free camera, far zoom, day/night, season and weather look, clean view, and animals kept in their buildings |
| `mods/AutoMiner` | Autopilot | One tap in the mines: walks to ores, gems and boulders, mines them, eats when low, breaks what blocks the way, can take the ladder |
| `mods/MachineMap` | Machine Map | See every machine you own, where, and what it is doing; shade them on the map |
| `mods/GrowNow` | Grow Now | An on-screen button grows every crop everywhere to harvest size at once |
| `mods/GhostFriend` | Hooded Lantern | A trinket with a small hooded spirit inside: it lights your way, fetches nearby items and forage, and speeds you up |
| `mods/StudyPage` | Study Page | A key opens one full screen page that shows study.md (Class 12 Chemistry notes included); replace the file with your own text |
| `mods/CozyCampfire` | Cozy Campfire | Tap a campfire to rest by it, twice a day; log seats and a glow show the rests left |
| `mods/Trapdoors` | Trapdoors | Glowing trapdoors you step on to travel; an editor places them and copies the coordinates |
| `mods/PocketNotes` | Pocket Notes | One button opens a quiet page to write or paste anything and read it again |
| `mods/GiftPlanner` | Gift Planner | Plan loved gifts for every villager from your chests and have them given on the next mornings (for Qi's Kindness) |
| `mods/CataloguePins` | Catalogue Pins | A star on each catalogue row: pin furniture, wallpaper and flooring, and pinned items move to the top |
| `mods/WalnutRecount` | Walnut Tracker | Every golden walnut source with found/total and ticks; also recount and free walnuts |
| `mods/PierreCabbage` | Pierre's Red Cabbage | Pierre sells Red Cabbage and its seeds all year |
| `mods/CustomKeys` | Custom Keys | Add your own movable on-screen keys |
| `mods/FarmDiary` | Farm Diary | A daily or weekly picture of your whole farm |

## Build with GitHub Actions

One-time setup, so the workflow can read the private `smapi-deps` repo:

1. GitHub > Settings > Developer settings > Personal access tokens > **Fine-grained tokens** > Generate new token.
2. Repository access: **Only select repositories** > `smapi-deps`. Permissions: **Contents: Read-only**.
3. In this repo: Settings > Secrets and variables > Actions > New repository secret.
   Name `DEPS_TOKEN`, value = the token. Never put the token in a file or a chat.
4. Actions tab > Build mods > Run workflow.

When the run is green, download `ChestPocket.zip`, `CustomKeys.zip`, `EasyTouch.zip`, `FairKiln.zip`, `FarmDiary.zip`, `MorningMeal.zip`, `PathGuide.zip`, `RangeGuide.zip`, `WalnutRecount.zip`, `AllSeasonSeeds.zip`, `TrinketSpeed.zip`, `ValleyTint.zip`, `GiftPlanner.zip`, `CataloguePins.zip`, `MachineMap.zip`, `TailorPreview.zip`, `BuilderView.zip`, `Autopilot.zip`, `StudyPage.zip`, `GrowNow.zip`, `GhostFriend.zip`, `PocketNotes.zip`, `Trapdoors.zip`, `CozyCampfire.zip` or `ScytheHarvest.zip` from the bottom of the run page and
install it with the SMAPI launcher on your phone.

## Build on your PC (optional, needs .NET 9 SDK)

    dotnet build mods/ChestPocket -c Release -p:GameDllPath="C:\path\to\android\game\dlls"

The mod folder appears in `dist/`.

## Layout

- `refs/` - small compile-time copies of the SMAPI signatures these mods use (the real SMAPI is on the phone).
  If a mod needs another SMAPI member, add it there.
- Game DLLs are never committed to this repo.
