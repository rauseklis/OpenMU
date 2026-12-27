# Battle armor sets

The reward sets of the long quest chain: seven copies of existing sets, bound to one character. The originals are
unchanged. Selling them (Honour Points, quest lock, once per character) is not part of this feature.

## Items

| Set | Class | Original set number | Battle number | Pieces (item groups) |
| --- | --- | --- | --- | --- |
| Battle Dragon | Blade Knight | 1 | 90 | 7, 8, 9, 10, 11 |
| Battle Legendary | Soul Master | 3 | 91 | 7, 8, 9, 10, 11 |
| Battle Guardian | Muse Elf | 14 | 92 | 7, 8, 9, 10, 11 |
| Battle Red Wing | Bloody Summoner | 40 | 93 | 7, 8, 9, 10, 11 |
| Battle Light Plate | Dark Lord | 25 | 94 | 7, 8, 9, 10, 11 |
| Battle Sacred | Rage Fighter | 59 | 95 | 7, 8, 9, 11 |
| Battle Storm Crow | Magic Gladiator | 15 | 96 | 8, 9, 10, 11 |

## Level, defense and jewels

Every piece is always +0 and no jewel can be used on it (Bless, Soul, Life, Harmony, refine stones). A piece has
Luck and no defense option. It gives 200 defense in a five piece set and 250 in the four piece sets (Battle Sacred and
Battle Storm Crow), so every complete set gives 1000. There is no level bonus of a complete set; the defense rate
bonus of a complete set applies as for the original sets.

## Speed

Attack speed on the gloves, set by the owner: Battle Dragon 40, Legendary 60, Guardian 30, Red Wing 50,
Light Plate 40, Storm Crow 50. Rage Fighters wear no gloves: the Battle claws (not built yet) should have a weapon
speed of 40 on each claw. All Battle boots show the same moving speed (2).

## Full set options

All five apply while every piece of one set is worn and none is broken.

| Option | Effect | Against |
| --- | --- | --- |
| Strip Buff | 10% chance per hit to remove one buff of the opponent | players |
| Emerald Soul | 10% of the damage is taken from mana, as long as there is mana | players |
| Adaptive Armor | after three hits of one kind (physical or magic), 15% less of this kind for 3 seconds | players |
| Critical guard | critical and excellent hits do 20% less damage | players |
| SD and AG | maximum shield and ability 15% higher | always |

Strip Buff removes skill buffs and the elf soldier's buff. It does not remove potions, scrolls, seals or other
premium and event effects. The list is in `GameLogic/BattleSet/BuffStripping.cs`, the numbers in
`GameLogic/BattleSet/BattleSets.cs`.

## Binding

`Item.BoundCharacterId` holds the owner. Whoever sells a piece sets it to the buyer's character id; a piece without
an owner binds to the first character who equips it.

A piece can only lie in the inventory, on the character or in the account vault. It cannot be traded, dropped, sold
to an NPC or in a personal shop, put into the chaos machine or another crafting window, or listed in the auction
house. Another character of the account can take it out of the vault but cannot wear it. These rules are checked by
the server.

## Installing

A new server creates the items with its configuration. An existing server gets them at the next start
(`BattleSetsUpdatePlugIn`), which also needs the database migration `AddItemBoundCharacter`. The client needs its
matching item and model data.
