// <copyright file="AddFallenGuardsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the two custom monsters "Fallen Guardian" (650) and "Fallen Sentinel" (651),
/// which reuse the Blood Castle Battle Guard 1/2 models, plus temporary test spawns
/// on the Duel Arena map so they can be checked in-game.
/// </summary>
/// <remarks>
/// The client renders monster numbers 650/651 through the custom cases added to
/// <c>ZzzCharacter.cpp</c> (model + darker tint; flying to follow). Without those client
/// changes the monsters exist on the server but show a wrong/missing model.
/// The Duel Arena spawns are only for testing; replace them with the real Icarus spawns later.
/// </remarks>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("F1A2B3C4-D5E6-47F8-9A0B-1C2D3E4F5A60")]
public class AddFallenGuardsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Add Fallen Guardian and Fallen Sentinel";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Adds the custom monsters Fallen Guardian (650) and Fallen Sentinel (651) and temporary Duel Arena test spawns.";

    private const short FallenGuardianNumber = 650;

    private const short FallenSentinelNumber = 651;

    private const byte DuelArenaMapNumber = 64;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddFallenGuards;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 28, 0, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var fallenGuardian = this.GetOrCreateMonster(context, gameConfiguration, FallenGuardianNumber, "Fallen Guardian");
        var fallenSentinel = this.GetOrCreateMonster(context, gameConfiguration, FallenSentinelNumber, "Fallen Sentinel");

        this.AddTestSpawns(context, gameConfiguration, fallenGuardian, fallenSentinel);

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Creates a monster definition if it does not exist yet. Stats are temporary and
    /// meant to be tuned later (via the admin panel on a live server, or a follow-up update).
    /// </summary>
    private MonsterDefinition GetOrCreateMonster(IContext context, GameConfiguration gameConfiguration, short number, string designation)
    {
        if (gameConfiguration.Monsters.FirstOrDefault(m => m.Number == number) is { } existing)
        {
            return existing;
        }

        var monster = context.CreateNew<MonsterDefinition>();
        gameConfiguration.Monsters.Add(monster);
        monster.Number = number;
        monster.Designation = designation;
        monster.MoveRange = 3;
        monster.AttackRange = 2; // melee range: uses the normal physical hit (no AttackSkill set)
        monster.ViewRange = 7;
        monster.MoveDelay = new TimeSpan(400 * TimeSpan.TicksPerMillisecond);
        monster.AttackDelay = new TimeSpan(1500 * TimeSpan.TicksPerMillisecond);
        monster.RespawnDelay = new TimeSpan(10 * TimeSpan.TicksPerSecond);
        monster.Attribute = 2;
        monster.NumberOfMaximumItemDrops = 0;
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

    /// <summary>
    /// Adds the temporary point spawns on the Duel Arena map (number 64).
    /// </summary>
    private void AddTestSpawns(IContext context, GameConfiguration gameConfiguration, MonsterDefinition fallenGuardian, MonsterDefinition fallenSentinel)
    {
        if (gameConfiguration.Maps.FirstOrDefault(m => m.Number == DuelArenaMapNumber) is not { } map)
        {
            return;
        }

        this.AddPointSpawn(context, map, 900, fallenGuardian, 91, 107);
        this.AddPointSpawn(context, map, 901, fallenSentinel, 91, 104);
    }

    /// <summary>
    /// Creates a single automatic point spawn and adds it to the given map, mirroring the
    /// manual approach used by <see cref="AddKanturuMapContentUpdatePlugIn"/> (the map
    /// initializer's helper can't be reused on an already existing map).
    /// </summary>
    private void AddPointSpawn(IContext context, GameMapDefinition map, short spawnNumber, MonsterDefinition monster, byte x, byte y)
    {
        if (map.MonsterSpawns.Any(s => s.MonsterDefinition == monster && s.X1 == x && s.Y1 == y))
        {
            return;
        }

        var area = context.CreateNew<MonsterSpawnArea>();
        area.SetGuid(map.Number, spawnNumber);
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
}
