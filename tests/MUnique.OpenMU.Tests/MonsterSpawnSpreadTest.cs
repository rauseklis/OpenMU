// <copyright file="MonsterSpawnSpreadTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MonsterDefinition = MUnique.OpenMU.Persistence.BasicModel.MonsterDefinition;

/// <summary>
/// Tests that the monsters of one spawn area start on different tiles.
/// </summary>
[TestFixture]
public class MonsterSpawnSpreadTest
{
    /// <summary>
    /// With two tiles and two monsters, the second one takes the free tile.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SecondMonsterTakesTheFreeTileAsync()
    {
        var gameContext = GameContextTestHelper.CreateGameContext();
        var definition = new MonsterDefinition { Id = Guid.NewGuid(), ObjectKind = NpcObjectKind.Monster };
        var map = (await gameContext.GetMapAsync(0).ConfigureAwait(false))!;
        var area = new MonsterSpawnArea { MonsterDefinition = definition, GameMap = map.Definition, X1 = 100, Y1 = 100, X2 = 101, Y2 = 100, Quantity = 2 };

        for (var attempt = 0; attempt < 20; attempt++)
        {
            var first = Create();
            await map.AddAsync(first).ConfigureAwait(false);
            var second = Create();

            Assert.That(second.Position, Is.Not.EqualTo(first.Position));
            await map.RemoveAsync(first).ConfigureAwait(false);
        }

        Monster Create()
        {
            var monster = new Monster(area, definition, map, NullDropGenerator.Instance, new Mock<INpcIntelligence>().Object, gameContext.PlugInManager, gameContext.PathFinderPool);
            monster.Initialize();
            return monster;
        }
    }
}
