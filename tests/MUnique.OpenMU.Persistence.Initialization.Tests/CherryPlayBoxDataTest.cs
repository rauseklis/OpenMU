// <copyright file="CherryPlayBoxDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the Cherry Blossom Play-Box as a small bonus of the ordinary monsters (level 20+, 0.05%, Inferno 0.10%)
/// and the update which installs it.
/// </summary>
[TestFixture]
internal class CherryPlayBoxDataTest
{
    /// <summary>
    /// Tests that in a new database every ordinary monster of level 20 or higher has the Play-Box bonus (0.05%),
    /// and no monster below level 20.
    /// </summary>
    [Test]
    public async Task OrdinaryMonstersFromLevelTwentyDropThePlayBoxAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        var groups = configuration.Maps.SelectMany(map => map.DropItemGroups).Distinct()
            .Where(group => group.ItemType == SpecialItemType.SmallBonus && group.PossibleItems.Any(item => item is { Group: 14, Number: 84 }))
            .ToList();
        Assert.That(groups, Is.Not.Empty);
        Assert.That(groups.All(group => group.Chance == CherryPlayBoxBonusSources.DefaultChance && group.ItemLevel == CherryPlayBoxBonusSources.BonusLevel), Is.True);
        Assert.That(groups.All(group => group.MinimumMonsterLevel == 20 && group.PossibleItems.Count == 1), Is.True);
        Assert.That(groups.All(group => group.Monster![Stats.Level] >= 20), Is.True);

        var lorencia = configuration.Maps.Single(map => map.Number == 0);
        Assert.That(lorencia.DropItemGroups.Any(group => groups.Contains(group) && group.Monster![Stats.Level] < 20), Is.False, "No Play-Box below level 20.");
        var spider = configuration.Monsters.Single(monster => monster.Number == 3);
        Assert.That(spider[Stats.Level], Is.LessThan(20));
        Assert.That(groups.Any(group => group.Monster == spider), Is.False);
    }

    /// <summary>
    /// Tests that the update gives Inferno 500x (server 0) its own Play-Box chance of 0.10%, keeps the other
    /// per-bonus chances, and gives the same result when applied twice.
    /// </summary>
    [Test]
    public async Task UpdateSetsTheInfernoChanceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var inferno = (await context.GetAsync<GameServerDefinition>().ConfigureAwait(false)).Single(server => server.ServerID == 0);
        inferno.SmallBonusLevelChances = "1=0.0033,5=0.03";

        var update = new CherryPlayBoxUpdatePlugIn();
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(inferno.SmallBonusLevelChances, Is.EqualTo("1=0.0033,5=0.03,0=0.001"));
        Assert.That(update.IsMandatory, Is.True);
        Assert.That(configuration.Monsters.Single(m => m.Number == 1111).DropItemGroups.Any(g => g.PossibleItems.Single() is { Group: 14, Number: 84 }), Is.True, "Dark Skeleton drops the Play-Box.");
    }

    /// <summary>
    /// Tests that the Play-Box chance replaces an existing Play-Box entry and keeps the other entries.
    /// </summary>
    [Test]
    public void SetPlayBoxChanceReplacesOnlyItsOwnEntry()
    {
        Assert.That(CherryPlayBoxBonusSources.SetPlayBoxChance(null, 0.001), Is.EqualTo("0=0.001"));
        Assert.That(CherryPlayBoxBonusSources.SetPlayBoxChance(string.Empty, 0.001), Is.EqualTo("0=0.001"));
        Assert.That(CherryPlayBoxBonusSources.SetPlayBoxChance("0=0.5, 7=0.001", 0.001), Is.EqualTo("7=0.001,0=0.001"));
        Assert.That(GameLogic.DefaultDropGenerator.ParseSmallBonusLevelChances("1=0.0033,0=0.001")[0], Is.EqualTo(0.001));
    }

    /// <summary>
    /// Tests that the installer does nothing on a new database, which has the update installed already.
    /// </summary>
    [Test]
    public async Task InstallerDoesNothingOnANewDatabaseAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);

        Assert.That(await CherryPlayBoxInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
