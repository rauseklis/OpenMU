// <copyright file="AddFallenAngelsPlugIn.cs" company="MUnique">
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
/// Adds the five fallen angels (1114-1118): the Chaos Castle warrior bodies with the white Blood Castle Archangel wings
/// and an Archangel weapon, drawn by the client (FallenAngels.cpp). Plus temporary test spawns in Devias and the Arena.
/// </summary>
/// <remarks>
/// All stats are temporary and the same for all five: level 100, 10 000 HP, everything else 100. The hit itself is the
/// normal monster attack; the attack skill only decides what the client shows: the Knight hits normally, the Lord shows
/// Force, the Elf shoots a single arrow (no skill, drawn by the client), the Wizard Energy Ball and the Summoner Drain
/// Life.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("C4D5E6F7-0819-4A2B-8D3E-4F5A6B7C8D90")]
public class AddFallenAngelsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add the fallen angels";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the five fallen angel monsters (1114-1118) and temporary test spawns in Devias and the Arena.";

    private const byte DeviasMapNumber = 2;

    private const byte ArenaMapNumber = 6;

    // Number, name, attack range, skill (null: normal hit), Devias tile, Arena tile. All tiles are walkable and not
    // a safezone (checked on the live terrain).
    private static readonly FallenAngel[] Angels =
    [
        new(1114, "Fallen Knight", 2, null, 239, 85, 90, 100),
        new(1115, "Fallen Lord", 3, SkillNumber.Force, 240, 87, 91, 101),
        new(1116, "Fallen Elf", 5, null, 238, 83, 89, 98),
        new(1117, "Fallen Wizard", 5, SkillNumber.EnergyBall, 241, 89, 92, 103),
        new(1118, "Fallen Summoner", 5, SkillNumber.DrainLife, 237, 87, 88, 101),
    ];

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddFallenAngels;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 28, 23, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var devias = gameConfiguration.Maps.FirstOrDefault(m => m.Number == DeviasMapNumber);
        var arena = gameConfiguration.Maps.FirstOrDefault(m => m.Number == ArenaMapNumber);
        foreach (var angel in Angels)
        {
            var monster = this.GetOrCreateMonster(context, gameConfiguration, angel);
            if (devias is not null)
            {
                this.AddSpawn(context, devias, monster, angel.DeviasX, angel.DeviasY);
            }

            if (arena is not null)
            {
                this.AddSpawn(context, arena, monster, angel.ArenaX, angel.ArenaY);
            }
        }

        return ValueTask.CompletedTask;
    }

    private MonsterDefinition GetOrCreateMonster(IContext context, GameConfiguration gameConfiguration, FallenAngel angel)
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
        if (angel.Skill is { } skillNumber)
        {
            monster.AttackSkill = gameConfiguration.Skills.FirstOrDefault(s => s.Number == (short)skillNumber);
        }

        var attributes = new Dictionary<AttributeDefinition, float>
        {
            { Stats.Level, 100 },
            { Stats.MaximumHealth, 10000 },
            { Stats.MinimumPhysBaseDmg, 100 },
            { Stats.MaximumPhysBaseDmg, 100 },
            { Stats.DefenseBase, 100 },
            { Stats.AttackRatePvm, 100 },
            { Stats.DefenseRatePvm, 100 },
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

    private readonly record struct FallenAngel(
        short Number,
        string Name,
        byte AttackRange,
        SkillNumber? Skill,
        byte DeviasX,
        byte DeviasY,
        byte ArenaX,
        byte ArenaY);
}
