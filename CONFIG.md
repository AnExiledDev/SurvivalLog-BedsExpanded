# Beds Expanded settings

Settings live in `BepInEx\config\com.dev.survivallog.bedsexpanded.cfg`, created the first time the game starts with the mod. Change them in game on the Mod Manager's Mods screen, where they take effect at once, or edit the file while the game is closed. Delete the file to get the defaults back.

## FoamBed, HeatedBed and CanopyBed

Each bed has its own section. On the Mod Manager's Mods screen (0.14.0 or newer), `Materials` and `Returns` show as item cards you pick from every item in the game, and the screen says when the bed cannot use a list.

| Setting | FoamBed | HeatedBed | CanopyBed | What it does |
| --- | --- | --- | --- | --- |
| `Recovery` | `1.5` | `1.375` | `1.375` | How much Stamina sleeping or napping in the bed gives, next to the plain Bed. `1` is the same as the plain Bed, `1.1` the Iron Single Bed and `1.25` the Wooden Bed. Applies from the next time you lie down. Any value from `0.5` to `5`. |
| `Materials` | `20377:2, 20373:1, 20103:4, 20214:3` | `20361:3, 20214:2, 20210:2, 20372:1` | `20106:4, 20376:2, 20361:1, 20214:3` | What crafting the bed's package takes, written as item id:count pairs split by commas. 20103 is Plastic Sheet, 20106 Wooden Plank, 20210 Electronic Components, 20214 Bandage, 20361 Iron Rod, 20372 Electrical Wire, 20373 Stainless Steel Plate, 20376 Wood Strip and 20377 Plywood. Up to 7 different items and up to 99 of each. A list the game cannot use (one it cannot read, an item that does not exist, a dye, or the same materials as another recipe) falls back to the default, with a line in `BepInEx\LogOutput.log` saying why. |
| `Returns` | blank | blank | blank | What the bed gives back when you take it down, written like `Materials`. Left blank, it gives back the share of its materials set by `ReturnPercent`. `none` gives nothing back. A list gives back exactly what it names, and it can name any item in the game. Up to 7 different items and up to 99 of each. A list the game cannot use gives back the `ReturnPercent` share instead, with a line in `BepInEx\LogOutput.log` saying why. |
| `CraftLevel` | `5` | `4` | `3` | The Production level you need to craft the bed. Its recipe shows at the workbench once you reach it. Any value from `2` to `5`. |
| `ShopPrice` | `240` | `160` | `140` | What the furniture shops ask for the bed before the disaster. The Wooden Bed costs 80 there. Any value from `0` to `9999`. |
| `ShopStock` | `1` | `2` | `2` | How many of the bed each furniture shop has for sale before the disaster. These are the shops that sell the Wooden Bed. `0` takes them off the shelves. If a shop already has more than this, its stock drops to this number. Beds you already bought stay yours. Any value from `0` to `20`. |

## Only in HeatedBed

| Setting | Default | What it does |
| --- | --- | --- |
| `PowerCost` | `8` | Power the bed draws while someone sleeps or naps in it. The rest of the time it draws nothing. The Electric Heater draws 8. Any value from `0` to `50`. |
| `HeatOutput` | `1` | How much the bed warms its room while someone sleeps or naps in it and it has power. The Electric Heater gives 1 and the Air Conditioner 2. Heaters in the same room add up. Any value from `0` to `10`. |

## Only in CanopyBed

| Setting | Default | What it does |
| --- | --- | --- |
| `WakeMorale` | `20` | How much Morale a full sleep in the bed gives. You get it when the sleep runs its full 6 hours. Waking early or taking a nap gives none. `0` turns it off. Any value from `0` to `100`. |

## Dismantle

| Setting | Default | What it does |
| --- | --- | --- |
| `ReturnPercent` | `50` | How much of its materials a bed gives back when you take it down, as a percent of its recipe. `50` is about half, like other furniture in the game. `0` gives nothing back and `100` gives back everything. The total is rounded down, but it is always at least one item unless this is `0`. A bed whose `Returns` list is filled in gives back that list instead. Any value from `0` to `100`. |

## Uninstall

| Setting | Default | What it does |
| --- | --- | --- |
| `UninstallPrep` | `false` | Turn this on before you remove the mod, then load your save. Every new bed's package, in bags, in storage, on the floor and anywhere else in the save, becomes a Wooden Bed Package, and the shops stop selling the new beds. Placed and packed beds are always saved as Wooden Beds, so they are already safe. Then save the game, quit, and remove `BedsExpanded.dll`. `BepInEx\LogOutput.log` says what was changed. Turning it off again does not change the packages back. |
