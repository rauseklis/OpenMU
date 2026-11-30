# Icarus Phoenix invasion — design

Status: **draft, waiting for the owner's approval.** Nothing is built yet.

## Intent

Loch's Feather is the item needed for the level 2 wing chaos-machine mix. The owner wants it to be rare and to come
from exactly one place: a daily event in Icarus where players fight through a motionless army of fallen angels and then
kill a Phoenix. Fewer, more contested feathers keep level 2 wings valuable.

## Goals

- A daily event at **20:00 Europe/Riga** (Latvian time, summer and winter time handled), lasting **30 minutes**.
- Phase 1: an immobile army of fallen angels (monsters 1114-1118) fills the dead-end pocket of Icarus around the
  Dark Phoenix's normal spawn (34, 238), roughly y=200 to y=240 and x=24 to x=54 (about 900 walkable tiles). They do
  not move but attack players in range.
- Phase 2: when **every** angel is dead, a stronger copy of the Dark Phoenix (monster 77) appears at the dead end.
- Exactly **3 Loch's Feathers** (item 13/14, level 0) are created per event, only if the Phoenix is killed:
  - Feather 1 goes to the player with the most damage dealt to the Phoenix.
  - Feathers 2 and 3 go to a weighted lottery (weight = damage dealt) among the other qualifying players.
  - A player wins at most one feather per event.
  - To qualify, a player must have dealt at least **25 %** of the Phoenix's maximum health in damage. This
    means at most 4 players can qualify. If fewer qualify, the remaining feathers are not created.
  - The feathers go straight into the winners' inventories. If an inventory is full, the feather drops at the winner's
    feet (builder to confirm the exact fallback).
- Loch's Feather becomes obtainable **only** from this event. Remove the other level 0 sources:
  - the Icarus drop group "Loch's Feather" (restricted to Dark Phoenix, chance 0.001);
  - the Doppelganger chest drop group "Loch's Feather" (8 %).
- Angels give a lot of experience (their normal level 100 experience). They drop Zen plus, at low chances, the
  ingredients that are otherwise rare: Spirit of the Dark Horse (13/31, level 0), Spirit of the Dark Raven
  (13/31, level 1) and Crest of Monarch (13/14, level 1). First chance: about 0.1 % per angel kill for each of the three
  (configurable; with 200+ angels that is a handful per event, to be tuned after testing). The Phoenix drops only the
  3 feathers, never these.
- Announcements: golden messages 10 minutes before, 1 minute before, at the start, when the Phoenix appears, and at the
  end (naming the winners, or saying the Phoenix was not killed).
- A gamemaster chat command to start and stop the event on demand, for testing.

## Non-goals

- No client change in the first PR; both monsters and their models already exist in the client.
- No change to existing fallen angel behaviour for their current spawns (the Devias and Arena test spawns stay as they are).
- No new monster definitions.
- The existing Crest of Monarch and Spirit drops (Icarus monsters, Doppelganger chests, level-gated monsters everywhere) are not touched; the angels are an extra source. The level 0 Loch's Feather is never an angel drop.
- Loch's Feathers already in players' inventories stay valid and tradable. The item stays tradable.

## Anti-goals (would be a failure even if it works)

- More than 3 feathers entering the game per day through this event.
- Any other source of level 0 Loch's Feather remaining.
- The normal Dark Phoenix or normal Icarus monsters getting broken by the event (stats leaking into the normal monster,
  monsters not coming back).
- The event staying active, or leaving monsters behind, after it ends or after a server restart.
- Any change that has to be tested on the live server first.

## Constraints

- Server only, C#, Windows build. Merging to server master auto-deploys to the live VPS; a plug-in or update runs against
  live data at first start, so **nothing is merged without the owner's explicit yes**.
- Registered like the other updates: an `UpdatePlugInBase` plus its installer in `src/Startup/Program.cs`, using the next
  free `UpdateVersion` number (the next free number: 197 at the time of writing, since 196 went to another change; builder to check master again before choosing).
- Config values live in the plug-in configuration so they can be changed without a code update.
- The event Phoenix must use the same monster number (77) so the client draws it, but with event-only stats.

## Approaches considered

| Approach | Trade-off | Verdict |
|----------|-----------|---------|
| **A. New event plug-in extending `BaseInvasionPlugIn`** | Reuses timetable, duration, start/end messages, spawn tracking and cleanup. New code only for two phases, damage tracking and the reward draw. Server only. | **Chosen** |
| B. Only configure an existing invasion | Cannot hold a monster back until a group is dead, cannot track damage or run a draw. | Does not fit |
| C. Full event system like Crywolf | Much larger, far more than the need. | Too big |

The owner picked A (by agreeing to the recommendation).

## Design details (as decided)

- **Army layout:** a dense grid (rank and file) in the pocket, one angel on about every second walkable tile, so about
  200-250 angels. Ranged types (Elf, Wizard, Summoner) towards the front, Knights and Lords at the back. Count, spacing
  and mix are configuration.
- **Immobility:** angels do not move (move range 0 / no pathing) but attack players in range. This is a server-side
  setting on the event instances only. It must not change monsters 1114-1118 for their existing spawns.
- **Toughness:** start "relatively tough": higher than the current placeholders (10 000 HP, about 100 damage). Exact first
  numbers are in configuration and will be raised after local testing and the first live run.
- **Normal monsters in the pocket:** the normal Icarus monsters inside the army area are cleared while the event runs and
  return afterwards. The normal Dark Phoenix (spawn 163) is treated the same way and loses its feather drop for good.
- **Phoenix:** the event copy has its own stats (health high enough to need a group; the 25 % rule needs it to be
  a real fight). It appears only when the last angel dies.
- **End:** the event ends when the Phoenix is killed (after the reward) or when the 30 minutes run out. On timeout,
  everything vanishes and nobody gets feathers. In both cases the normal monsters are restored.
- **Timezone:** the event times itself in `Europe/Riga` independent of the server-wide timezone setting.

## Left to the builder

- Exact first stats (angel and Phoenix health, damage, defence), army count and spacing, within the "relatively tough" guidance.
- How damage to the Phoenix is tracked (likely an `IAttackableGotHitPlugIn` or the existing killer/attacker bookkeeping).
- The inventory-full fallback for the feather.
- Whether the drop-group removals are done by an update plug-in on live data (they must be: existing databases hold
  these rows), and keeping new databases consistent by also fixing the seed data in `Icarus.cs` and `DoppelgangerMonsters.cs`.
- Unit tests for the draw (one winner each, damage weighting, qualification threshold, at most 3 feathers, fewer than
  3 qualifiers), the two-phase state, and the restoration of normal monsters.
- A local test plan with exact steps for the owner. Per the owner's rule the owner runs the game client; we give steps and the log lines to send back.

## Open items for the owner

None blocking. Tuning numbers will be revisited after the first local test.
