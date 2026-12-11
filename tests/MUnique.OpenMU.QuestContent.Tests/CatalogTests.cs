// <copyright file="CatalogTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Tests;

using MUnique.OpenMU.QuestContent.Catalog;

/// <summary>
/// Tests the monster and map catalogue.
/// </summary>
[TestFixture]
public class CatalogTests
{
    private static GameCatalog? _catalog;

    /// <summary>
    /// The Elite Yeti is a monster which spawns on Devias.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CatalogHasEliteYetiOnDeviasAsync()
    {
        var catalog = await GetCatalogAsync().ConfigureAwait(false);

        var yeti = catalog.Monsters.Single(m => m.Number == 20);
        Assert.That(yeti.Name, Is.EqualTo("Elite Yeti"));
        Assert.That(catalog.Spawns.Any(s => s.Monster == 20 && s.Map == 2 && s.MapName == "Devias"), Is.True);
    }

    /// <summary>
    /// Every monster which spawns somewhere has a level and health.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EverySpawningMonsterHasLevelAndHealthAsync()
    {
        var catalog = await GetCatalogAsync().ConfigureAwait(false);

        var spawning = catalog.Spawns.Select(s => s.Monster).Distinct().ToList();
        Assert.That(spawning, Is.Not.Empty);
        foreach (var number in spawning)
        {
            var monster = catalog.Monsters.Single(m => m.Number == number);
            Assert.That(monster.Level, Is.GreaterThan(0), monster.Name);
            Assert.That(monster.Health, Is.GreaterThan(0), monster.Name);
        }
    }

    private static async Task<GameCatalog> GetCatalogAsync() => _catalog ??= await CatalogBuilder.BuildAsync().ConfigureAwait(false);
}
