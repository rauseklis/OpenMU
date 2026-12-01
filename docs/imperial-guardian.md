# Imperial Guardian (Fortress of the Imperial Guardian)

A party event on both servers, ported from MUnique/OpenMU (#992) with this server's own rewards,
daily limit and game master commands (update 205). The party fights through 3 zones (4 on Sunday)
of a fortress, with up to 10 minutes per zone.

## How to enter

- Talk to **Jerint** in Devias (229/221). A party is required (up to 5 players, level 150 to 400).
- Monday to Saturday you need a **Gaion's Order**. Five **Suspicious Scrap of Paper** turn into one by
  themselves. A scrap drops with a chance of 0.1% from monsters of level **72 and higher**
  (the weakest monster of Tarkan, the Mutant, is level 72).
- On Sunday you need a **Complete Secromicon**: six Secromicon Fragments (dropped by the six
  weekday bosses, 1 to 3 per boss) and a Jewel of Chaos in the Chaos Machine.
- Every player needs their own ticket, and can enter **once per day** (day change in the time zone of the
  server). A game master can allow another entry with `/igreset <name>`.

## The days

| Day | Map |
| --- | --- |
| Monday, Thursday | 69 |
| Tuesday, Friday | 70 |
| Wednesday, Saturday | 71 |
| Sunday | 72 (4 zones) |

The monsters are not scaled: their health, damage and defense are the same for every party
(the weekday bosses have 1.1 to 1.6 million health, Gaion 1.8 million, Jerint 1 million, the other monsters 53,000 to 300,000).

## Rewards when the event is completed

Every player who is still in the event gets the experience and the Goblin Points. The items drop where
the last monster died and can be picked up by the party.

| | Monday to Saturday | Sunday |
| --- | --- | --- |
| Experience | 1,000,000 | 2,000,000 |
| Goblin Points per player | 20 | 50 |
| Reward drops | 3 | 5 |

Each reward drop is exactly one of the rewards below (the chances add up to 100%).
"Jewel" is one of Chaos, Bless, Soul, Life or Creation with an equal chance. A Box of Kundun always
gives an Excellent item.

| Reward | Monday to Saturday | Sunday |
| --- | --- | --- |
| Jewel | 36% | 31% |
| Box of Kundun +3 | 15% | - |
| Box of Kundun +4 | 15% | 17.5% |
| Box of Kundun +5 | - | 17.5% |
| Silver Box (Ancient, middle tier) | 20% | 20% |
| Golden Box (Ancient, highest tier) | 7% | 10% |
| Cherry Blossom Play-Box | 5% | - |
| Feather of Condor | 1% | 2% |
| Flame of Condor | 1% | 2% |

## Game master commands

| Command | What it does |
| --- | --- |
| `/startig <name>` | Lets the player and their party enter today's event without a ticket and without the daily limit. |
| `/igreset <name>` | Allows the online player another entry today. |
| `/startdoppel <name>` | Lets the player and their party enter the Doppelganger without a ticket. |

## Settings

All numbers are settings of the **Imperial Guardian** feature plug-in in the admin panel: `SuccessGoblinPoints`,
`SundaySuccessGoblinPoints`, `RewardDropCount`, `SundayRewardDropCount`, `RewardDrops`, `SundayRewardDrops`,
`ExperienceRewards`, `SundayExperienceMultiplier`, `IsLimitedToOneEntryPerDay` and the monster `MonsterScalings`
(empty = no scaling). The chances of the reward lists should add up to 100%.
The day of the last entry of a character is stored as the character attribute "Imperial Guardian last entry day".
