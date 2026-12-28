// <copyright file="DungeonSkeletonsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds a camp of six Chief Skeleton Warriors to the Dungeon around 159, 43, and gives two monsters
/// and their quests the names which the game client shows.
/// </summary>
[PlugIn]
[Guid("9C3E71A4-52BD-4F06-8A19-D7E4350B6F82")]
public sealed class DungeonSkeletonsUpdatePlugIn : UpdatePlugInBase
{
    private const short SkeletonNumber = 16;
    private const byte CentreX = 159;
    private const byte CentreY = 43;
    private const byte Radius = 3; // 7x7, like the other farm spots

    private static readonly (short Number, string OldName, string ClientName)[] Renames =
    [
        (SkeletonNumber, "Elite Skeleton", "Chief Skeleton Warrior"),
        (8, "Poison Bull", "Poison Bull Fighter"),
    ];

    /// <inheritdoc />
    public override string Name => "Chief Skeleton Warriors in the Dungeon";

    /// <inheritdoc />
    public override string Description => "Adds six Chief Skeleton Warriors to the Dungeon and uses the client's monster names in quests.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.DungeonSkeletons;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 13, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var (number, oldName, clientName) in Renames)
        {
            var monster = gameConfiguration.Monsters.Single(m => m.Number == number);
            if (monster.Designation.ToString() == oldName)
            {
                monster.Designation = clientName;
            }

            foreach (var quest in gameConfiguration.Monsters.SelectMany(m => m.Quests))
            {
                var name = quest.Name.ToString()!;
                if (name.Contains(oldName, StringComparison.Ordinal) && !name.Contains(clientName, StringComparison.Ordinal))
                {
                    quest.Name = name.Replace(oldName, clientName, StringComparison.Ordinal);
                }
            }
        }

        var dungeon = gameConfiguration.Maps.First(map => map.Number == VersionSeasonSix.Maps.Dungeon.Number && map.Discriminator == 0);
        if (dungeon.MonsterSpawns.Any(spawn => spawn.MonsterDefinition?.Number == SkeletonNumber
                                               && spawn.X1 == CentreX - Radius && spawn.Y1 == CentreY - Radius))
        {
            return ValueTask.CompletedTask;
        }

        var area = context.CreateNew<MonsterSpawnArea>();
        dungeon.MonsterSpawns.Add(area);
        area.GameMap = dungeon;
        area.MonsterDefinition = gameConfiguration.Monsters.Single(monster => monster.Number == SkeletonNumber);
        area.Quantity = 6;
        area.SpawnTrigger = SpawnTrigger.Automatic;
        area.Direction = Direction.Undefined;
        area.X1 = CentreX - Radius;
        area.X2 = CentreX + Radius;
        area.Y1 = CentreY - Radius;
        area.Y2 = CentreY + Radius;
        return ValueTask.CompletedTask;
    }
}
