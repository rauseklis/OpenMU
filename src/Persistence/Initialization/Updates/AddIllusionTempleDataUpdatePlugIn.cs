// <copyright file="AddIllusionTempleDataUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the illusion temple event to an existing database (ported from MUnique/OpenMU #974 and its fixes):
/// the mini game definitions of the six temples, the arena monsters, the statue, guardian and storage spawns,
/// the sacred relic, the magic effects of the special skills, Mirage's dialog, the safezone (Devias) and a
/// drop chance of 0.2% for the ticket parts.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("6B1F3E85-2C47-4D9A-8E30-5A7C1D9F4B26")]
public class AddIllusionTempleDataUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug in name.
    /// </summary>
    internal const string PlugInName = "Add Illusion Temple data";

    /// <summary>
    /// The plug in description.
    /// </summary>
    internal const string PlugInDescription = "This update adds the illusion temple event configuration.";

    private const short StoneStatueNumber = 380;
    private const short AllianceGuardianNumber = 381;
    private const short IllusionGuardianNumber = 382;
    private const short AllianceItemStorageNumber = 383;
    private const short IllusionItemStorageNumber = 384;

    /// <summary>
    /// The previous "Cursed Statue" / "Captured Stone Statue" NPCs (658 to 668), which were placeholders on the temple maps.
    /// </summary>
    private const short ObsoleteStatueRangeStart = 658;

    private const short ObsoleteStatueRangeEnd = 668;

    /// <summary>
    /// The map numbers of the six temples, and the first number of their three arena monster variants.
    /// </summary>
    private static readonly (byte MapNumber, short ArenaMonsterBase)[] Temples =
    {
        (IllusionTemple1.Number, 386),
        (IllusionTemple2.Number, 389),
        (IllusionTemple3.Number, 392),
        (IllusionTemple4.Number, 395),
        (IllusionTemple5.Number, 398),
        (IllusionTemple6.Number, 401),
    };

    /// <summary>
    /// The pool of statue positions, shared by all temples. Only one of them is active at a time.
    /// </summary>
    private static readonly (byte X, byte Y)[] StatuePositions = { (207, 047), (134, 121) };

    /// <summary>
    /// The 32 positions of the roaming arena monsters, shared by all temples - the monster at each position
    /// cycles through the three variants of the temple.
    /// </summary>
    private static readonly (byte X, byte Y)[] ArenaMonsterPositions =
    {
        (131, 93), (131, 89), (131, 85),
        (168, 123), (164, 123), (160, 123),
        (169, 48), (169, 52), (169, 56),
        (206, 85), (206, 81), (206, 77),
        (158, 85), (168, 94), (169, 75),
        (179, 85), (157, 66), (162, 66),
        (150, 78), (150, 73), (176, 103),
        (181, 103), (187, 98), (187, 92),
        (197, 57), (141, 113), (193, 61),
        (145, 109), (189, 65), (149, 105),
        (167, 87), (171, 83),
    };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddIllusionTempleData;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => false;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 3, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        IllusionTempleData.AddArenaMonsters(context, gameConfiguration);
        this.AddMapSpawns(context, gameConfiguration);
        FixSafezoneMaps(gameConfiguration);
        new IllusionTempleInitializer(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// The safezone of the temple maps defaulted to the map itself, so a player who is sent to his "safezone"
    /// would be sent right back into the arena. Their safezone is Devias.
    /// </summary>
    private static void FixSafezoneMaps(GameConfiguration gameConfiguration)
    {
        var devias = gameConfiguration.Maps.FirstOrDefault(map => map.Number == Devias.Number);
        if (devias is null)
        {
            return;
        }

        foreach (var temple in Temples)
        {
            if (gameConfiguration.Maps.FirstOrDefault(m => m.Number == temple.MapNumber) is { } map)
            {
                map.SafezoneMap = devias;
            }
        }
    }

    /// <summary>
    /// Removes the previous placeholder statues (NPC 658 to 668) of a temple map.
    /// </summary>
    private static void RemoveObsoleteStatueSpawns(GameMapDefinition map)
    {
        var obsoleteSpawns = map.MonsterSpawns
            .Where(spawn => spawn.MonsterDefinition?.Number is >= ObsoleteStatueRangeStart and <= ObsoleteStatueRangeEnd)
            .ToList();
        foreach (var spawn in obsoleteSpawns)
        {
            map.MonsterSpawns.Remove(spawn);
        }
    }

    /// <summary>
    /// Adds the stone statue, team guardian, storage and arena monster spawns to the six temple maps, with the
    /// same spawn numbers as the map initializers of a new database.
    /// </summary>
    private void AddMapSpawns(IContext context, GameConfiguration gameConfiguration)
    {
        var stoneStatue = gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == StoneStatueNumber);
        var allianceGuardian = gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == AllianceGuardianNumber);
        var illusionGuardian = gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == IllusionGuardianNumber);
        var allianceBox = gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == AllianceItemStorageNumber);
        var illusionBox = gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == IllusionItemStorageNumber);
        if (stoneStatue is null || allianceGuardian is null || illusionGuardian is null || allianceBox is null || illusionBox is null)
        {
            return;
        }

        foreach (var temple in Temples)
        {
            if (gameConfiguration.Maps.FirstOrDefault(m => m.Number == temple.MapNumber) is not { } map)
            {
                continue;
            }

            short spawnNumber = 100;
            foreach (var (x, y) in StatuePositions)
            {
                // Only one of the pool positions is spawned at a time, randomly picked by the game logic.
                this.AddSpawn(context, map, spawnNumber++, stoneStatue, x, y, Direction.South, SpawnTrigger.ManuallyForEvent);
            }

            this.AddSpawn(context, map, 110, allianceGuardian, 139, 046, Direction.SouthEast, SpawnTrigger.AutomaticDuringEvent);
            this.AddSpawn(context, map, 111, illusionGuardian, 194, 123, Direction.SouthEast, SpawnTrigger.AutomaticDuringEvent);
            this.AddSpawn(context, map, 112, allianceBox, 141, 059, Direction.South, SpawnTrigger.AutomaticDuringEvent);
            this.AddSpawn(context, map, 113, illusionBox, 194, 113, Direction.South, SpawnTrigger.AutomaticDuringEvent);

            for (var i = 0; i < ArenaMonsterPositions.Length; i++)
            {
                var monsterNumber = (short)(temple.ArenaMonsterBase + (i % 3));
                if (gameConfiguration.Monsters.FirstOrDefault(monster => monster.Number == monsterNumber) is not { } monsterDefinition)
                {
                    continue;
                }

                var (x, y) = ArenaMonsterPositions[i];
                this.AddSpawn(context, map, (short)(120 + i), monsterDefinition, x, y, Direction.Undefined, SpawnTrigger.AutomaticDuringEvent);
            }

            // Only after adding the new spawns: the obsolete ones used the spawn numbers 100 to 110, so the
            // ones whose id got reused by a new spawn have already been overwritten in place.
            RemoveObsoleteStatueSpawns(map);
        }
    }

    /// <summary>
    /// Adds a spawn with a deterministic id to the map. If the map already has a spawn with the same id
    /// (e.g. one of the obsolete statue spawns), it is overwritten instead - creating a second entity with
    /// the same id would fail when saving.
    /// </summary>
    private void AddSpawn(IContext context, GameMapDefinition map, short spawnNumber, MonsterDefinition monsterDefinition, byte x, byte y, Direction direction, SpawnTrigger spawnTrigger)
    {
        var id = GuidHelper.CreateGuid<MonsterSpawnArea>(map.Number, spawnNumber);
        var area = map.MonsterSpawns.FirstOrDefault(spawn => spawn.GetId() == id);
        if (area is null)
        {
            area = context.CreateNew<MonsterSpawnArea>();
            area.SetGuid(id);
            map.MonsterSpawns.Add(area);
        }

        area.GameMap = map;
        area.MonsterDefinition = monsterDefinition;
        area.Quantity = 1;
        area.Direction = direction;
        area.SpawnTrigger = spawnTrigger;
        area.X1 = x;
        area.X2 = x;
        area.Y1 = y;
        area.Y2 = y;
        area.WaveNumber = 0;
    }
}
