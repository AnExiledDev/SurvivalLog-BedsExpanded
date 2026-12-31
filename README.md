# Beds Expanded

Adds three new beds to Survival Log. Each one is good at something different.

- **Memory Foam Bed**: gives the most Stamina of any bed.
- **Heated Bed**: warms its room while someone sleeps in it.
- **Canopy Bed**: gives Morale when you sleep the full 6 hours.

Each bed goes where a Wooden Bed goes and has its own model and icon. You can craft one in any of the game's 8 colors, or dye it later like other furniture. The color goes on the Memory Foam Bed's duvet, the Heated Bed's quilt and the Canopy Bed's curtains.

## What each bed gives

These are the numbers with the default settings, before talents and buffs. You can change every number for the three new beds.

| Bed | Full 6-hour sleep | 1.5-hour nap | Extra |
| --- | --- | --- | --- |
| Bed (the plain one) | 70 Stamina | 18 Stamina | Yoga, once a day |
| Iron Single Bed | 77 Stamina | 19.8 Stamina | |
| Wooden Bed | 87.5 Stamina | 22.5 Stamina | |
| Memory Foam Bed | 105 Stamina | 27 Stamina | |
| Heated Bed | 96.25 Stamina | 24.75 Stamina | Warms the room like an Electric Heater and draws 8 power while in use |
| Canopy Bed | 96.25 Stamina | 24.75 Stamina | 20 Morale after a full sleep |

- A sleep ends early once your Stamina is full, so you only get the whole amount if you go to bed tired enough.
- Waking early or taking a nap in the Canopy Bed gives no extra Morale.
- The Heated Bed turns itself on when someone sleeps or naps in it and off when they get up. It draws no power the rest of the time. You can sleep in it without power, but it won't warm the room.

All three beds have a Christmas look. It works like the Christmas looks in the game: pick it in the Renovation tab of Planning Mode. You need the game's free Christmas DLC, Survival Log: Christmas at World's End, and to claim its Christmas Furniture Skins in your save.

The mod comes in English, Chinese, Korean, Japanese, Russian, French and Spanish. Korean, Japanese, Russian, French and Spanish are machine translations. The beds' names and descriptions follow the game's language pack. The game has no French pack, so French covers only the mod's settings, once you pick it in Exiled's Toolkit's `Language` setting.

## Getting them

- **Craft them** at the workbench. Each recipe shows once you reach its Production level.
- **Buy them** before the disaster in the furniture shops that sell the Wooden Bed.

| Bed | Production level | Materials | Shop price | In each shop |
| --- | --- | --- | --- | --- |
| Memory Foam Bed | 5 | 2 Plywood, 1 Stainless Steel Plate, 4 Plastic Sheet, 3 Bandage | 240 | 1 |
| Heated Bed | 4 | 3 Iron Rod, 2 Bandage, 2 Electronic Components, 1 Electrical Wire | 160 | 2 |
| Canopy Bed | 3 | 4 Wooden Plank, 2 Wood Strip, 1 Iron Rod, 3 Bandage | 140 | 2 |

These are the defaults, and you can change all of them. Taking a bed down gives back about half of its materials by default.

**Test buttons**: with Cheat Menu installed, its Mod tests tab gets two buttons. One lists the numbers each bed is using. The other unlocks all three recipes right away.

## Settings

Settings live in `BepInEx\config\com.dev.survivallog.bedsexpanded.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, or edit the file while the game is closed. See [CONFIG.md](CONFIG.md) for every setting.

## Save safety

The game saves each new bed as a Wooden Bed, and the mod turns it back when the save loads. Without the mod, your new beds become Wooden Beds and the save still loads.

## Uninstall

A new bed's package in a bag or in storage would be lost without the mod, so do this first:

1. Turn on `UninstallPrep` (on the Mods screen, or in the config file while the game is closed).
2. Load your save. Every new bed's package, wherever it is, becomes a Wooden Bed Package, and the shops stop selling the new beds. `BepInEx\LogOutput.log` says what was changed.
3. Save the game. Do steps 2 and 3 for each save you want to keep, then quit.

Then delete `BedsExpanded.dll` from the `BepInEx\plugins` folder. To remove its settings too, also delete `com.dev.survivallog.bedsexpanded.cfg` from `BepInEx\config`.

## Requirements

- Survival Log 1.2.24806.
- BepInEx for Survival Log.
- [Exiled's Toolkit](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit) 0.55.0 or newer. Beds Expanded does not load without it. It applies settings changed on the Mod Manager's Mods screen without a restart.
- Optional: [Mod Manager](https://www.nexusmods.com/survivallog/mods/73). With it, you can change every setting in game on its Mods screen and see what each one does, without opening the config file. Each bed's materials and what it gives back when taken down show as item cards with the item's picture and name: pick an item from a list and set how many, with no item ids to look up.

## Install

1. Install the [BepInEx Pack for Survival Log](https://www.nexusmods.com/survivallog/mods/12) (if no other mods were installed before, start the game once so BepInEx finishes setup, then quit).
2. Install Exiled's Toolkit. Download `ExiledToolkit-x.y.z.zip` from [its latest release](https://github.com/AnExiledDev/SurvivalLog-ExiledToolkit/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/61), and extract it into the game folder (the folder with `SurvivalLog.exe`).
3. Download `BedsExpanded-x.y.z.zip` from the [latest release](https://github.com/AnExiledDev/SurvivalLog-BedsExpanded/releases/latest) or from [Nexus Mods](https://www.nexusmods.com/survivallog/mods/171), and extract it into the game folder too. It puts `BedsExpanded.dll` in `BepInEx/plugins`.

## Configuration

See [CONFIG.md](CONFIG.md).

## Feedback and bug reports

Found a bug, have an idea, or something feels off? Come say hi in the [unofficial modding Discord for Survival Log](https://discord.gg/pDrQtqbZgb). When reporting a bug, attach `BepInEx\LogOutput.log`.

To reach me directly, message `exiled.dev` on Discord. You can find me in the [unofficial modding Discord](https://discord.gg/pDrQtqbZgb) and the [official Survival Log Discord](https://discord.gg/MZGg4gQAUe). I'm also on X as [@AnExiledDev](https://x.com/AnExiledDev).

## License

MIT
