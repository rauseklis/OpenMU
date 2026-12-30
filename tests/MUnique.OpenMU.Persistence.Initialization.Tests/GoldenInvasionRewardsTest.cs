// <copyright file="GoldenInvasionRewardsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the monster counts and drops of the Golden Invasion.
/// </summary>
[TestFixture]
internal class GoldenInvasionRewardsTest
{
    private static readonly DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler Handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;

    /// <summary>Registers the string converter like the server does.</summary>
    [SetUp]
    public void RegisterServerConverters()
    {
        JsonConverterRegistry.ClearConverters();
        JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
    }

    /// <summary>Removes the converter again.</summary>
    [TearDown]
    public void ClearServerConverters() => JsonConverterRegistry.ClearConverters();

    /// <summary>A new database and an updated old one get the same counts and drops, also when applied twice.</summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateSetsCountsAndDropsAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        AssertDrops(configuration);

        foreach (var number in new[] { 54, 81, 83 })
        {
            configuration.Monsters.Single(m => m.Number == number).DropItemGroups.Clear();
        }

        var plugInConfiguration = configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(GoldenInvasionPlugIn).GUID);
        var live = plugInConfiguration.GetConfiguration<PeriodicInvasionConfiguration>(Handler)!;
        foreach (var mob in live.Mobs)
        {
            mob.Count = (ushort)(mob.MonsterId is 43 or 78 or 54 or 81 or 83 ? 20 : 10);
        }

        plugInConfiguration.SetConfiguration(live, Handler);

        var update = new GoldenInvasionRewardsUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        AssertDrops(configuration);
        var counts = plugInConfiguration.GetConfiguration<PeriodicInvasionConfiguration>(Handler)!.Mobs.ToDictionary(m => m.MonsterId, m => (int)m.Count);
        Assert.That(counts[43], Is.EqualTo(2));
        Assert.That(counts[78], Is.EqualTo(5));
        Assert.That(counts.Where(c => c.Key is not (43 or 78)).Select(c => c.Value), Is.All.EqualTo(3));
        Assert.That(counts, Has.Count.EqualTo(9));
    }

    private static void AssertDrops(GameConfiguration configuration)
    {
        foreach (var (number, boxLevel, large, small) in new[] { (54, 8, 50, 5), (81, 9, 100, 10), (83, 10, 150, 15) })
        {
            var monster = configuration.Monsters.Single(m => m.Number == number);
            var groups = monster.DropItemGroups.OrderByDescending(g => g.Chance).ThenByDescending(g => g.ItemLevel).ToList();
            Assert.That(groups, Has.Count.EqualTo(3));
            Assert.That(groups[0].Chance, Is.EqualTo(0.5));
            Assert.That(groups[0].ItemLevel, Is.EqualTo(boxLevel));
            Assert.That(groups[0].PossibleItems.Single().Number, Is.EqualTo(11));
            Assert.That(groups.Skip(1).Select(g => (int)g.ItemLevel!), Is.EqualTo(new[] { large, small }));
            Assert.That(groups.Skip(1).Select(g => g.ItemType), Is.All.EqualTo(SpecialItemType.MoneyTenThousands));
            Assert.That(DefaultDropGenerator.HasCompleteOwnDropTable(monster), Is.True);
        }
    }
}
