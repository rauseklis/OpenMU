// <copyright file="DungeonHellSpidersUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds a camp of six Hell Spiders to the Dungeon around 112, 22.
/// </summary>
[PlugIn]
[Guid("4F0B2D97-1C6A-4E38-A5D4-8B93E07C216A")]
public sealed class DungeonHellSpidersUpdatePlugIn : UpdatePlugInBase
{
    private const short HellSpiderNumber = 13;
    private const byte CentreX = 112;
    private const byte CentreY = 22;
    private const byte Radius = 3; // 7x7, like the other farm spots

    /// <inheritdoc />
    public override string Name => "Hell Spiders in the Dungeon";

    /// <inheritdoc />
    public override string Description => "Adds six Hell Spiders to the Dungeon around 112, 22.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.DungeonHellSpiders;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// Adds the camp. Also used when a new database is created, which records all updates as installed.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    internal static void AddContent(IContext context, GameConfiguration gameConfiguration)
    {
        var dungeon = gameConfiguration.Maps.First(map => map.Number == VersionSeasonSix.Maps.Dungeon.Number && map.Discriminator == 0);
        if (dungeon.MonsterSpawns.Any(spawn => spawn.MonsterDefinition?.Number == HellSpiderNumber
                                               && spawn.X1 == CentreX - Radius && spawn.Y1 == CentreY - Radius))
        {
            return;
        }

        var area = context.CreateNew<MonsterSpawnArea>();
        dungeon.MonsterSpawns.Add(area);
        area.GameMap = dungeon;
        area.MonsterDefinition = gameConfiguration.Monsters.Single(monster => monster.Number == HellSpiderNumber);
        area.Quantity = 6;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        area.Direction = Direction.Undefined;
        area.X1 = CentreX - Radius;
        area.X2 = CentreX + Radius;
        area.Y1 = CentreY - Radius;
        area.Y2 = CentreY + Radius;
        return;
    }

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        AddContent(context, gameConfiguration);
        return ValueTask.CompletedTask;
    }
}
