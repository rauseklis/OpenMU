// <copyright file="AddBloodCastleAngelsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Skills;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the two fightable Blood Castle angels (1119 Archangel Guardian, 1120 Messenger Guardian): real monsters drawn
/// by the client with the models of the Blood Castle quest NPCs (Archangel 232 and Messenger of Archangel 233), plus
/// temporary test spawns in Devias.
/// </summary>
/// <remarks>
/// The quest NPCs 232 and 233 are not touched: the Blood Castle quest looks for the number 232. The stats are those of the Devias Worm, for testing.
/// The hit itself is the normal monster attack; the attack skill only decides what the client shows.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("D5E6F708-192A-4B3C-9E4F-5A6B7C8D9EA1")]
public class AddBloodCastleAngelsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add the fightable Blood Castle angels";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the Archangel Guardian (1119) and Messenger Guardian (1120) monsters and temporary test spawns in Devias.";

    private const byte DeviasMapNumber = 2;

    // Number, name, attack range, skill. Both have the stats of the Devias Worm (level 20, 600 health, 75-80 damage,
    // 25 defense) for the first test; the range is what the skill needs.
    private static readonly Angel[] Angels =
    [
        new(1119, "Archangel Guardian", 5, SkillNumber.EvilSpirit),
        new(1120, "Messenger Guardian", 3, SkillNumber.Hellfire),
    ];

    // Monster number, Devias x, Devias y. All tiles are walkable and not a safezone (checked on the Devias terrain).
    private static readonly (short Number, byte X, byte Y)[] DeviasSpawns =
    [
        (1119, 235, 84),
        (1119, 235, 88),
        (1120, 243, 84),
        (1120, 243, 88),
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddBloodCastleAngels;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var devias = gameConfiguration.Maps.FirstOrDefault(m => m.Number == DeviasMapNumber);
        foreach (var angel in Angels)
        {
            var monster = this.GetOrCreateMonster(context, gameConfiguration, angel);
            if (devias is null)
            {
                continue;
            }

            foreach (var spawn in DeviasSpawns.Where(s => s.Number == angel.Number))
            {
                this.AddSpawn(context, devias, monster, spawn.X, spawn.Y);
            }
        }

        return ValueTask.CompletedTask;
    }

    private MonsterDefinition GetOrCreateMonster(IContext context, GameConfiguration gameConfiguration, Angel angel)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == angel.Number) is { } existing)
        {
            return existing;
        }

        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = angel.Number;
        monster.Designation = angel.Name;
        monster.MoveRange = 3;
        monster.AttackRange = angel.AttackRange;
        monster.ViewRange = 7;
        monster.MoveDelay = TimeSpan.FromMilliseconds(400);
        monster.AttackDelay = TimeSpan.FromMilliseconds(1500);
        monster.RespawnDelay = TimeSpan.FromSeconds(10);
        monster.Attribute = 2;
        monster.NumberOfMaximumItemDrops = 0;
        monster.AttackSkill = gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)angel.Skill);

        var attributes = new Dictionary<AttributeDefinition, float>
        {
            { Stats.Level, 20 },
            { Stats.MaximumHealth, 600 },
            { Stats.MinimumPhysBaseDmg, 75 },
            { Stats.MaximumPhysBaseDmg, 80 },
            { Stats.DefenseBase, 25 },
            { Stats.AttackRatePvm, 100 },
            { Stats.DefenseRatePvm, 25 },
        };
        monster.AddAttributes(attributes, context, gameConfiguration);
        return monster;
    }

    private void AddSpawn(IContext context, GameMapDefinition map, MonsterDefinition monster, byte x, byte y)
    {
        if (map.MonsterSpawns.Any(s => s.MonsterDefinition == monster && s.X1 == x && s.Y1 == y))
        {
            return;
        }

        // No SetGuid: a fixed id could clash with an existing spawn of the map; a new random id never does.
        var area = context.CreateNew<MonsterSpawnArea>();
        area.GameMap = map;
        area.MonsterDefinition = monster;
        area.Quantity = 1;
        area.Direction = Direction.SouthEast;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        area.X1 = x;
        area.X2 = x;
        area.Y1 = y;
        area.Y2 = y;
        map.MonsterSpawns.Add(area);
    }

    private readonly record struct Angel(
        short Number,
        string Name,
        byte AttackRange,
        SkillNumber Skill);
}
