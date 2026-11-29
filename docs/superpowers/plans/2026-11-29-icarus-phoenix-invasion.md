# Icarus Phoenix Invasion Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (native, inline) to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax.

**Goal:** A daily 20:00 (Europe/Riga) Icarus event: an immobile fallen-angel army must be killed, then a Dark Phoenix appears; its kill hands out exactly 3 Loch's Feathers (top damage dealer + weighted lottery), and every other level 0 feather source is removed.

**Architecture:** A new `IcarusPhoenixInvasionPlugIn` modelled on `DarkSkeletonInvasionPlugIn` (extends `BaseInvasionPlugIn<T>`, own `InvasionGameServerState`, GM start/stop, per-game-server enable list). Pure logic (reward draw, army grid) lives in small static classes with unit tests. A data-update plug-in removes the old feather drop groups.

**Tech Stack:** C# / .NET 10, NUnit + Moq (`tests/MUnique.OpenMU.Tests`, `tests/MUnique.OpenMU.Persistence.Initialization.Tests`), OpenMU `UpdatePlugInBase`.

**Spec:** `docs/superpowers/specs/2026-11-29-icarus-phoenix-invasion-design.md`

## Global Constraints

- Server only; no client change. Windows build. Nothing is merged or deployed without the owner's explicit yes.
- Time: 20:00 `Europe/Riga`; fight lasts 30 min (`TaskDuration`); announcements 10 min and 1 min before, at start, when the Phoenix appears, at the end.
- Exactly 3 feathers per event (Loch's Feather = group 13, number 14, level 0): winner 1 = top damage; winners 2-3 = lottery weighted by damage; nobody twice; qualify at >= 25 % of the Phoenix's max health in damage; unclaimed feathers are not created.
- Monster 77 (Dark Phoenix) is reused with event-only stats; angels are 1114-1118; no new monster definitions; existing Devias/Arena angel spawns and their definitions are untouched.
- Angels: normal level-100 experience, drop Zen plus ~0.1 % each of Spirit level 0 (13/31), Spirit level 1 (13/31), Crest of Monarch (13/14 level 1). Phoenix drops only the 3 feathers.
- Army area: Icarus (map 10), x 24-54, y 200-240, one angel every 2nd walkable tile; Phoenix at (34, 238).
- Update plug-in uses the next free `UpdateVersion` (196 is the highest now, so 197) and an installer registered in `src/Startup/Program.cs`.

## Review Focus

- Zero qualifying players: no feathers are created and the end message says so.
- One qualifying player: gets feather 1 only; the lottery has nobody to pick.
- A winner who left the game or has a full inventory: the feather drops at their feet / is skipped without a crash.
- Phoenix killed and timer expiring in the same second: rewards are paid once.
- Server restart mid-event (state lost): nothing stays on the map; the normal Dark Phoenix and monsters are present again.
- Two game servers: the event runs only on the configured servers (default `[0]`).

---

### Task 1: Reward draw

**Files:** Create `src/GameLogic/PlugIns/InvasionEvents/PhoenixRewardDraw.cs`; Test `tests/MUnique.OpenMU.Tests/PhoenixRewardDrawTest.cs`

**Interfaces:**
- Produces: `public static class PhoenixRewardDraw { public static IReadOnlyList<TKey> SelectWinners<TKey>(IReadOnlyDictionary<TKey, long> damage, long phoenixMaxHealth, double minimumShare, int featherCount, Func<int, int> nextInt) where TKey : notnull; }` (`nextInt(n)` returns 0..n-1.)

- [ ] **Step 1: Failing tests** — `NobodyQualifies_ReturnsEmpty` (all below 25 %); `OneQualifier_GetsOnlyFirstFeather` (list has exactly that key); `TopDamageAlwaysWinsFirst` (3 qualifiers 400k/300k/260k of 1M, expect first element is the 400k key regardless of `nextInt`); `NoDuplicates_AndAtMostFeatherCount` (4 qualifiers, featherCount 3, result distinct, Count == 3); `LotteryIsWeightedByDamage` (two others with weights 300k and 100k, `nextInt` returning a value inside the first one's range picks it; a value inside the second's picks that); `ThresholdIsInclusive` (exactly 25 % qualifies); `NonPositiveFeatherCount_ReturnsEmpty`.
- [ ] **Step 2:** `dotnet test tests/MUnique.OpenMU.Tests --filter PhoenixRewardDrawTest` — expect compile failure.
- [ ] **Step 3: Implement** `SelectWinners`: qualifiers = damage >= minimumShare * phoenixMaxHealth, ordered by damage descending (stable); first = top; the rest drawn without replacement with weight = damage via `nextInt(totalWeight)` (clamp total to int by scaling if needed, e.g. divide weights by 1000 using `long` math and `nextInt((int)Math.Min(total, int.MaxValue))`).
- [ ] **Step 4:** run the tests; expect PASS.
- [ ] **Step 5:** commit `feat: Phoenix reward draw`.

### Task 2: Army layout

**Files:** Create `src/GameLogic/PlugIns/InvasionEvents/IcarusArmyLayout.cs`; Test `tests/MUnique.OpenMU.Tests/IcarusArmyLayoutTest.cs`

**Interfaces:**
- Produces: `public readonly record struct ArmyPosition(byte X, byte Y, short MonsterNumber);` `public static class IcarusArmyLayout { public static IReadOnlyList<ArmyPosition> Build(Func<int, int, bool> isWalkable, int x1, int y1, int x2, int y2, int spacing, IReadOnlyList<short> monsterNumbersFrontToBack); }` Front = smallest y.

- [ ] **Step 1: Failing tests** — `OnlyWalkableTiles` (a map with a wall column has no angel on it); `SpacingGrid` (open 10x10, spacing 2 → positions all have even offsets from x1/y1, count 25); `NoDuplicatePositions`; `FrontRowsUseFrontTypes` (3 types over 6 rows: first two rows type[0], last two rows type[2]); `EmptyTypes_Throws`.
- [ ] **Step 2:** run, expect failure.
- [ ] **Step 3: Implement**: iterate y = y1..y2 step spacing, x = x1..x2 step spacing, keep walkable; row band index = floor(rowIndex * types.Count / rowCount).
- [ ] **Step 4:** run, PASS. **Step 5:** commit `feat: Icarus army layout`.

### Task 3: Configuration

**Files:** Create `src/GameLogic/PlugIns/InvasionEvents/IcarusPhoenixInvasionConfiguration.cs`; Test in `tests/MUnique.OpenMU.Tests/IcarusPhoenixInvasionTest.cs`

**Interfaces:**
- Produces: `public class IcarusPhoenixInvasionConfiguration : PeriodicInvasionConfiguration` with `static Default`, and properties (all `[Display]`-annotated): `IList<byte> GameServerIds` (default `[0]`), `string TimeZoneId` ("Europe/Riga"), `ushort MapId` (10), `byte AreaX1/AreaY1/AreaX2/AreaY2` (24, 200, 54, 240), `byte PhoenixX/PhoenixY` (34, 238), `byte Spacing` (2), `IList<short> AngelsFrontToBack` ([1116, 1117, 1118, 1115, 1114]), `int FeatherCount` (3), `double MinimumDamageShare` (0.25), `float AngelHealth/AngelMinDamage/AngelMaxDamage/AngelDefense` (30000/250/350/300), `float PhoenixHealth/PhoenixDefense/PhoenixMinDamage/PhoenixMaxDamage` (3000000/400/500/600), `uint AngelZen` (20000), `double SpiritHorseChance/SpiritRavenChance/CrestChance` (0.001 each), `LocalizedString` messages (10-min warning, 1-min warning, start, phoenix appeared, phoenix killed with `{winners}`, not killed). Base values: `TaskDuration` 30 min, `PreStartMessageDelay` 10 min, `Timetable [20:00]`.

- [ ] **Step 1: Test** `DefaultConfiguration` asserting every default above (like `DarkSkeletonInvasionTest.DefaultConfiguration`). **Step 2:** run, fail. **Step 3:** implement. **Step 4:** pass. **Step 5:** commit.

### Task 4: Event plug-in — timing, phases, rewards

**Files:** Create `src/GameLogic/PlugIns/InvasionEvents/IcarusPhoenixInvasionPlugIn.cs`; Test `IcarusPhoenixInvasionTest.cs`

**Interfaces:**
- Consumes: Tasks 1-3; `BaseInvasionPlugIn.CreateMonstersAsync(gameContext, logger, gameMap, definition, quantity, announceDeath, x, y)`, `OnMonsterInitializing`, `OnMonsterCreated`, `GetEndMessage` (see `DarkSkeletonInvasionPlugIn`).
- Produces: `[PlugIn] [Guid(new)] public sealed class IcarusPhoenixInvasionPlugIn : BaseInvasionPlugIn<IcarusPhoenixInvasionConfiguration>, ISupportDefaultCustomConfiguration, IAttackableGotHitPlugIn` with `IsEnabledOn(IGameContext)`, `IsRunning(IGameContext)`, `StartByGameMaster(IGameContext)`, `StopByGameMaster(IGameContext) : bool`; `IsItTimeToStart` fires at `Timetable - PreStartMessageDelay` in `TimeZoneId` (fall back to `gameContext.ServerTimeZone` when the id is unknown).

- [ ] **Step 1: Failing tests** (pattern of `DarkSkeletonInvasionTest`, using its context helper): `StartsOnlyOnConfiguredServers`; `TimeToStart_IsTenMinutesBeforeEightRiga` (config with a test clock-free helper `internal static bool IsTimeToStart(config, utcNow)` asserted for 17:50 UTC and 18:50 UTC to cover winter/summer); `Phase1SpawnsArmy_NoPhoenixYet`; `LastAngelDeath_SpawnsPhoenix_AtDeadEnd`; `PhoenixKill_PaysThreeFeathers_ToTopAndLotteryWinners` (players with damages 40 %/30 %/5 %: two feathers only, the 5 % player gets none); `PhoenixKill_PaysOnlyOnce`; `Timeout_NoFeathers_AllMonstersRemoved`; `StopByGameMaster_EndsAndCleansUp`; `PhoenixHasEventStats_NormalPhoenixKeepsDefinitionStats` (event stats via element on the instance only).
- [ ] **Step 2:** run, fail.
- [ ] **Step 3: Implement.** Phase state in a private `IcarusPhoenixState : InvasionGameServerState` (living angel count, Phoenix reference, damage dictionary `ConcurrentDictionary<Player,long>`, flags: stop requested, warned-1-minute, rewarded). `OnStartedAsync`: spawn grid via `IcarusArmyLayout.Build(terrain.WalkMap...)` skipping a 2-tile radius around the Phoenix tile; angels get event stats and `Stats.IsFrozen` (constant element 1) in `OnMonsterInitializing` so they never walk but still attack (`BasicMonsterIntelligence` already lets frozen monsters attack in range). Each angel's `Died` decrements the count; at zero spawn monster 77 at (PhoenixX, PhoenixY) with event stats and announce. `AttackableGotHit` adds `hitInfo.HealthDamage` to the state damage dictionary when `attackable` is the state's Phoenix and attacker is a `Player`. Phoenix `Died`: compute winners via Task 1 (`nextInt = Random.Shared.Next`), pay each (inventory via `player.PersistenceContext.CreateNew<Item>()` + `Inventory.AddItemAsync`, fallback `new DroppedItem(new TemporaryItem{...}, player.Position, map, null, player.GetAsEnumerable())` like `CrywolfContext.DropRewardAsync`), announce winners, then end the event early (`state.NextRunUtc = DateTime.UtcNow`). Override `ExecuteTaskAsync` to send the 1-minute warning while `Prepared`. `OnFinishedAsync`: base cleanup (removes remaining event monsters), then restore normal monsters (Task 5).
- [ ] **Step 4:** run the tests, expect PASS. **Step 5:** commit.

### Task 5: Normal monsters out of the pocket, and angel drops

**Files:** Modify `IcarusPhoenixInvasionPlugIn.cs`; Test `IcarusPhoenixInvasionTest.cs`

**Interfaces:** Consumes Task 4 state. Produces: private helpers `ClearNormalMonstersAsync(GameMap, state)` and `RestoreNormalMonstersAsync(GameMap, state)`; angel `Died` handler `DropAngelLootAsync(Monster, DeathInformation)`.

- [ ] **Step 1: Failing tests**: `NormalMonstersInArea_AreRemovedAtStart_AndBackAtEnd` (a normal monster inside the rectangle, one outside; after start only the outside one is on the map; after finish the inside one is back and alive, including after a GM stop); `AngelKill_DropsZen_AndWithForcedChance_SpiritAndCrest` (inject chance 1.0 via config; assert the dropped item definitions/levels: 13/31 level 0, 13/31 level 1, 13/14 level 1; and never 13/14 level 0).
- [ ] **Step 2:** run, fail. **Step 3:** Implement: at `OnStartedAsync` (before spawning angels) remove every non-event `Monster` of the map whose position is inside the area (`map.RemoveAsync`), remembering them in the state; at `OnFinishedAsync` bring them back with `map.RespawnAsync(monster)` after `monster.Initialize()` (as `AttackableNpcBase.RespawnAsync` does). Loot: on angel `Died`, find the killer via `map.GetObject(e.KillerId) as Player` (skip if none), roll each chance with `Random.Shared.NextDouble()`, create `TemporaryItem` via the same pattern as `JewelRainDropHelper.TryCreateItem`, drop at the angel's position as `DroppedItem(item, pos, map, null, killer.GetAsEnumerable())`, Zen as `DroppedMoney(amount, pos, map, shares)` (see `HandleMoneyDropAsync` in `AttackableNpcBase`; simplest: `killer` receives money through the same helper if `ShouldDropMoney` is false).
- [ ] **Step 4:** run, PASS. **Step 5:** commit.

### Task 6: GM commands

**Files:** Create `src/GameLogic/PlugIns/ChatCommands/StartIcarusPhoenixChatCommandPlugIn.cs`, `StopIcarusPhoenixChatCommandPlugIn.cs` (same shape as `StartDarkInvasionChatCommandPlugInBase`, `CharacterStatus.GameMaster`, keys `/startphoenix`, `/stopphoenix`, new `[Guid]`s); Test: `StartCommand_StartsEvent_And_StopEndsIt`.

- [ ] **Steps:** failing test via the plug-in methods + command `HandleCommandAsync` with a test player → implement → pass → commit.

### Task 7: Remove the other feather sources (data update)

**Files:** Create `src/Persistence/Initialization/Updates/IcarusPhoenixFeatherOnlyPlugIn.cs` and `IcarusPhoenixFeatherOnlyInstaller.cs`; Modify `UpdateVersion.cs` (add `IcarusPhoenixFeatherOnly = 197`), `src/Startup/Program.cs` (call the installer next to `RemoveBloodCastleAngelsInstaller.ApplyIfNeededAsync`, line ~898), `Maps/Icarus.cs` (drop the "Loch's Feather" group, keep the crest) and `Events/DoppelgangerMonsters.cs` (drop the 8 % feather group, keep jewels and crest); Test in `tests/MUnique.OpenMU.Persistence.Initialization.Tests/`.

**Interfaces:** Produces `IcarusPhoenixFeatherOnlyPlugIn : UpdatePlugInBase` (`Version`, `DataInitializationKey`, `Name`, `Description`, `CreatedAt`, `IsMandatory = true`) whose `ApplyAsync` deletes drop groups whose only item is Loch's Feather level 0: map groups with description "Loch's Feather" (Icarus) and monster groups named "...: Loch's Feather" (Doppelganger chests), removing them from `GameConfiguration.DropItemGroups`, every map's `DropItemGroups`, and the monsters' `DropItemGroups`; it leaves any "Crest of Monarch" group. Model on `FixChaosMixesPlugInSeason6` (delete pattern) and `AddFallenAngelsInstaller`.

- [ ] **Step 1: Failing test:** on a freshly initialised Season 6 configuration (seed fixed), no `DropItemGroup` contains Loch's Feather at level 0 except none; crest groups still exist; the update applied to an *old* configuration (seed with the groups re-added) removes them and is idempotent.
- [ ] **Step 2-4:** implement, run `dotnet test tests/MUnique.OpenMU.Persistence.Initialization.Tests`, pass. **Step 5:** commit.

### Task 8: Full verification and hand-over

- [ ] `dotnet build OpenMU.sln -c Release` (Windows) with 0 errors; `dotnet test` for both touched test projects: all pass.
- [ ] Write `docs/superpowers/specs/2026-11-29-icarus-phoenix-invasion-test-steps.md`: how the owner starts a local server, which GM command to use, what to look for and which log lines to send back; also lists the numbers to tune.
- [ ] Push the branch and open a PR against `master` (not merged), body with the summary, the test results, and the line "waiting for the owner's explicit yes before merge".

## Self-review

- Spec coverage: schedule/timezone (T4), army + immobility (T2, T4), Phoenix after army (T4), reward rules (T1, T4), other sources removed (T7), angel exp/drops (T5, exp is automatic), announcements (T3, T4), GM command (T6), normal monsters cleared (T5), no client change (constraints).
- Open calls to confirm with the owner at hand-over: default server `[0]` only; stat numbers are first guesses.
