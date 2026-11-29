# Icarus Phoenix invasion — how to test it

Design: `2026-11-29-icarus-phoenix-invasion-design.md`. Plan: `../plans/2026-11-29-icarus-phoenix-invasion.md`.

**Never test on the live server or its database.** Use a throwaway copy of the database and a second server with shifted
ports, as described in the client repo (`docs/OPERATIONS.md`, "Working and testing", and
`docs/jewel-bank-handover-2026-10-20.md`, "Trying it in the game"). This branch needs no client change: the fallen
angels (1114-1118) and the Dark Phoenix (77) are already drawn by the client you have.

## Start the test server

1. Copy the database: `CREATE DATABASE phoenixtest TEMPLATE openmu;` and shift the ports in it (the three port settings from the handover above).
2. Run this branch (`feature/icarus-phoenix-invasion`) against `phoenixtest` on another web port. At the first start the server installs
   update 196, which removes Loch's Feather from the old drop groups (Icarus Dark Phoenix drop, Doppelganger chests). In the console you
   should see: `Removed Loch's Feather (level 0) from all drop groups: it now only comes from the Icarus Phoenix invasion.`
3. Point the client's `config.ini` (`ServerPort`) at the test server's connect port and log in with a GameMaster character (status 32).

## Run the event

1. Go to Icarus and stand outside the army area (the end of the corridor, y 200-240, x 24-54). Stay clear of the dead end around (34, 238).
2. Type `/startphoenix`. A golden message appears; after about 3 seconds the battle begins: the fallen angels appear in ranks over the end of the corridor.
3. Check:
   - [ ] about 200+ angels stand in a grid, front rows are the ranged types (Elf, Wizard, Summoner), back rows Lord and Knight
   - [ ] the angels do **not** move, but hit you when you come into their range
   - [ ] the normal monsters (and the normal Dark Phoenix) that used to be in that area are gone while the event runs
   - [ ] killing an angel gives a lot of experience, drops Zen, and rarely a Spirit (Dark Horse/Raven) or a Crest of Monarch
   - [ ] killing the **last** angel makes the Phoenix appear at the dead end, with a golden message
   - [ ] the Phoenix does not move; killing it ends the event
4. To see the reward you need a character with at least 25 % of the Phoenix's health in damage. The Phoenix has 3 000 000 health by default, so
   it is easier to make it weaker for the test: in the admin panel, plug-in settings of **Icarus Phoenix Invasion**, set `Angel Health` to
   a low number (for example 500) and `Phoenix Health` to 50 000, then run `/stopphoenix` and `/startphoenix` again.
   - [ ] with one or two characters dealing most of the damage: the top character gets a Loch's Feather in the inventory; a second qualified character may get one
   - [ ] a character below 25 % gets nothing
   - [ ] a golden message names the winners
   - [ ] after the event, the normal monsters and the normal Dark Phoenix are back in the area (it can take a moment); the normal Dark Phoenix drops no Loch's Feather
5. `/stopphoenix` ends the event immediately; nobody gets a feather. Letting the 30 minutes run out does the same.
6. Check the schedule: in the admin panel the plug-in's time table shows 20:00 with the zone `Europe/Riga`. The announcement goes out at 19:50, a one-minute warning at 19:59.

## What to send back

- What you saw for each checkbox above, and anything that looks wrong (angels moving, the Phoenix missing, a client freeze).
- Server console lines containing `Icarus Phoenix invasion` (for example how many angels were standing, who got a feather).
- Client log: `MuError.log` in the client folder.

## Numbers to tune afterwards (all in the plug-in settings, no code change)

Angel health/damage/defence, Phoenix health/damage/defence, angel spacing (2 = every second tile), angel Zen, the three drop chances
(0.001 = 0.1 %), the number of feathers (3), the qualifying share (0.25), the start time and the time zone.

## Not covered by automated tests

Real client rendering and sound, the real Icarus terrain (the army area x 24-54, y 200-240 and the Phoenix spot (34, 238) were read from the
terrain file; the walkable tiles are filtered at start), the number of monsters on the server at once, the two game servers (the event is
enabled for game server 0 only by default).
