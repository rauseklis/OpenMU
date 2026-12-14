// <copyright file="ElfSoldierQuestsRemovedTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which takes all quests away from the Shadow Phantom Soldier (Elf Soldier, 257).
/// </summary>
[TestFixture]
internal class ElfSoldierQuestsRemovedTest
{
    private const short ElfSoldierNumber = 257;

    /// <summary>
    /// The soldier has no quests anymore, while the other quest givers keep theirs.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SoldierLosesAllQuestsOthersKeepTheirsAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var soldier = configuration.Monsters.Single(m => m.Number == ElfSoldierNumber);
        var others = configuration.Monsters.Where(m => m.Number != ElfSoldierNumber).ToDictionary(m => m.Number, m => m.Quests.Count);
        Assert.That(soldier.Quests, Is.Not.Empty);

        await new ElfSoldierQuestsRemovedUpdatePlugIn().ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        Assert.That(soldier.Quests, Is.Empty);
        foreach (var (number, count) in others)
        {
            Assert.That(configuration.Monsters.Single(m => m.Number == number).Quests, Has.Count.EqualTo(count), $"NPC {number}");
        }
    }

    /// <summary>
    /// Applying the update twice changes nothing more.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ApplyingTwiceIsHarmlessAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var update = new ElfSoldierQuestsRemovedUpdatePlugIn();

        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        Assert.That(configuration.Monsters.Single(m => m.Number == ElfSoldierNumber).Quests, Is.Empty);
    }

    private static async Task<(InMemoryPersistenceContextProvider Provider, GameConfiguration Configuration)> CreateAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (provider, configuration);
    }
}
