# Illusion Temple

A team event on both servers, ported from MUnique/OpenMU (#974 and its fixes up to 2026-11-27) with this server's
own rewards (update 206, packets 0.9.27). Two teams fight in a temple: they carry the sacred relic from the
stone statue to their own storage to score points.

## How to enter

- Talk to **Mirage** in Devias (197/53) or Elbeland (55/243) while the entrance is open, with a **Scroll of Blood**
  of the level of the temple and the entrance fee.
- The Chaos Goblin combines an **Old Scroll** and an **Illusion Sorcerer Covenant** of the same level into a
  Scroll of Blood. Both drop with a chance of **0.2%** on both servers (level 1 to 6, by the level of the monster:
  Old Scroll from monster level 66, Covenant from monster level 70).
- The temple is chosen by the level of the character:

| Temple | Character level | Entrance fee |
| --- | --- | --- |
| 1 | 220 to 270 | 3,000,000 |
| 2 | 271 to 320 | 4,000,000 |
| 3 | 321 to 350 | 5,000,000 |
| 4 | 351 to 380 | 6,000,000 |
| 5 | 381 to 400 | 7,000,000 |
| 6 | master class | 8,000,000 |

## The match

- **4 times a day**: 01:30, 07:30, 13:30 and 19:30 (server time). The times are a placeholder until the final
  times are decided; they are a setting (see below).
- The entrance is open for 5 minutes, the match lasts 15 minutes. At least 2 and at most 10 players per temple.
- The players are split into the **allied forces** and the **illusion forces**.
- Only one stone statue is up at a time. The player who talks to it carries the relic; the team which brings it to
  its own storage scores a point. If the carrier dies, the relic falls to the ground, and only the participants can
  pick it up.
- A team with **7 points** wins at once. When the time is up, the team with more points wins, if it has at least
  2 points. Otherwise (and on a draw) nobody wins.
- Killing a player of the other team gives 1 skill point, killing an arena monster 2. They pay the four special skills
  of the event (Order of Protection, Restraint and Weaken 5 points, Tracking 10).
- The strength of the monsters is the standard Season 6 strength.

## Rewards (only the winning team)

| Temple | Experience | Jewel of Chaos | Extra items |
| --- | --- | --- | --- |
| 1 | 2,000,000 | 1 | 1 |
| 2 | 4,000,000 | 1 | 2 |
| 3 | 8,000,000 | 1 | 3 |
| 4 | 10,000,000 | 1 | 4 |
| 5 | 12,000,000 | 1 | 5 |
| 6 | 15,000,000 **master** experience | 1 | 6 |

- Every extra item is one of Jewel of Bless, Soul, Life, Creation, or a fruit (Energy, Vitality, Agility,
  Strength, Command), each with the same chance. Never Chaos, Guardian or Gemstone.
- The experience is fixed; it isn't multiplied by the experience rate of the server.
- The items go straight to the **Jewel Bank** of the winner, because the players leave the temple as soon as they
  close the result dialog. Only if that fails, they are dropped where the winner stands.

## Game master commands

| Command | What it does |
| --- | --- |
| `/startit` | Starts the illusion temple at the next possible time. |
| `/stopit` | Ends all running temples of the server right away, as if the time was up. |

## Settings

All numbers are settings of the **IllusionTempleStartPlugIn** in the admin panel: `Timetable`, `MinimumPlayerCount`,
`ExperienceRewards` (one entry per temple), `MasterExperienceTemple`, `ChaosRewardCount`, `ExtraRewardsPerTemple`
and `ExtraRewardItems`. The level ranges and the entrance fees are in the mini game definitions.

## Differences to the original OpenMU

- The rewards (upstream: 100,000 experience times the temple number, nothing else).
- The minimum player count is a setting of the plug-in instead of a new database column, so no database migration is needed.
- The talk plug-ins of the statue and the storages work with their default NPC, if none is configured.
- Only the Illusion Temple packets of upstream #1390/#1391 were taken (not the castle siege and other packets).
