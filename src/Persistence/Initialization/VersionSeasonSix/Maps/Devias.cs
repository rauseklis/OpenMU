// <copyright file="Devias.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The initialization for the Devias map.
/// </summary>
internal class Devias : Version095d.Maps.Devias
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Devias"/> class.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    public Devias(IContext context, GameConfiguration gameConfiguration)
        : base(context, gameConfiguration)
    {
    }

    /// <summary>The x coordinate of Roland the Quest Master.</summary>
    internal const byte RolandX = 197;

    /// <summary>The y coordinate of Roland the Quest Master.</summary>
    internal const byte RolandY = 53;

    /// <summary>The x coordinate of the Illusion Sorcerer, who stands next to Roland.</summary>
    internal const byte IllusionSorcererX = 200;

    /// <summary>The y coordinate of the Illusion Sorcerer.</summary>
    internal const byte IllusionSorcererY = 53;

    /// <summary>How many of the Elite Yeti spawns are standard Yetis instead.</summary>
    internal const short YetiQuantity = 100;

    /// <summary>The spawn number of the standard Yetis.</summary>
    internal const short YetiSpawnNumber = 150;

    /// <inheritdoc/>
    protected override string TerrainVersionPrefix => string.Empty;

    /// <inheritdoc/>
    protected override IEnumerable<MonsterSpawnArea> CreateMonsterSpawns()
    {
        var spawns = base.CreateMonsterSpawns().ToList();
        var area = spawns.Where(s => s.MonsterDefinition?.Number == 20).MaxBy(s => s.Quantity)!;
        area.Quantity -= YetiQuantity;
        spawns.Add(this.CreateMonsterSpawn(YetiSpawnNumber, this.NpcDictionary[19], area.X1, area.X2, area.Y1, area.Y2, YetiQuantity));
        return spawns;
    }

    /// <inheritdoc/>
    protected override IEnumerable<MonsterSpawnArea> CreateNpcSpawns()
    {
        foreach (var npc in base.CreateNpcSpawns())
        {
            yield return npc;
        }

        yield return this.CreateMonsterSpawn(30, this.NpcDictionary[540], 233, 66, Direction.SouthWest);
        yield return this.CreateMonsterSpawn(31, this.NpcDictionary[406], 181, 35, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(32, this.NpcDictionary[385], RolandX, RolandY, Direction.SouthWest); // Roland the Quest Master
        yield return this.CreateMonsterSpawn(43, this.NpcDictionary[405], IllusionSorcererX, IllusionSorcererY, Direction.SouthWest); // Illusion Sorcerer
        yield return this.CreateMonsterSpawn(33, this.NpcDictionary[478], 191, 17, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(34, this.NpcDictionary[256], 193, 13, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(35, this.NpcDictionary[522], 229, 221, Direction.SouthWest);
        yield return this.CreateMonsterSpawn(36, this.NpcDictionary[257], 219, 76, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(37, this.NpcDictionary[566], 204, 61, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(38, this.NpcDictionary[379], 13, 28, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(39, this.NpcDictionary[229], 197, 48, Direction.SouthEast, SpawnTrigger.Wandering); // Marlon
        yield return this.CreateMonsterSpawn(40, this.NpcDictionary[233], 217, 29, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(41, this.NpcDictionary[233], 217, 20, Direction.SouthEast);
        yield return this.CreateMonsterSpawn(42, this.NpcDictionary[568], 225, 52, Direction.South, SpawnTrigger.Wandering); // Wandering Merchant Zyro
    }
}