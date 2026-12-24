// <copyright file="DeathKingDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the Death King (55) and the Death Bone (56) of the Death King invasion.
/// </summary>
[TestFixture]
internal class DeathKingDataTest
{
    private const short DeathKing = 55;

    private const short DeathBone = 56;

    /// <summary>
    /// Tests that a new database contains both monsters with their drops and no normal spawn,
    /// and that the installer has nothing to do.
    /// </summary>
    [Test]
    public async Task NewDatabaseContainsTheMonstersAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        AssertMonsters(configuration);
        Assert.That(configuration.Maps.SelectMany(m => m.MonsterSpawns).Any(s => s.MonsterDefinition?.Number is DeathKing or DeathBone), Is.False);
        Assert.That(await AddDeathKingInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// Tests that the update adds the monsters to a database which doesn't have them, once.
    /// </summary>
    [Test]
    public async Task UpdateAddsTheMonstersOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        foreach (var monster in configuration.Monsters.Where(m => m.Number is DeathKing or DeathBone).ToList())
        {
            foreach (var group in monster.DropItemGroups.ToList())
            {
                configuration.DropItemGroups.Remove(group);
            }

            configuration.Monsters.Remove(monster);
        }

        var update = new AddDeathKingUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        AssertMonsters(configuration);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    private static void AssertMonsters(GameConfiguration configuration)
    {
        var king = configuration.Monsters.Single(m => m.Number == DeathKing);
        var bone = configuration.Monsters.Single(m => m.Number == DeathBone);
        Assert.That((king[Stats.Level], king[Stats.MaximumHealth]), Is.EqualTo((110f, 500000f)));
        Assert.That((bone[Stats.Level], bone[Stats.MaximumHealth]), Is.EqualTo((90f, 50000f)));
        Assert.That(DefaultDropGenerator.HasCompleteOwnDropTable(king), Is.True);
        Assert.That(DefaultDropGenerator.HasCompleteOwnDropTable(bone), Is.True);

        Assert.That(
            king.DropItemGroups.Select(g => ((string)g.PossibleItems.Single().Name, g.Chance)),
            Is.EquivalentTo(new[] { ("Silver Box", 0.85), ("Golden Box", 0.15) }));

        var fruits = bone.DropItemGroups.Where(g => g.PossibleItems.Count > 0).ToList();
        Assert.That(fruits.Select(g => g.ItemLevel), Is.EquivalentTo(new byte?[] { 0, 1, 2, 3, 4 }));
        Assert.That(fruits.Sum(g => g.Chance), Is.EqualTo(0.5).Within(1e-9));
        var zen = bone.DropItemGroups.Single(g => g.ItemType == SpecialItemType.Money);
        Assert.That((zen.Chance, zen.ItemLevel), Is.EqualTo((0.5, (byte?)100)));
    }
}
