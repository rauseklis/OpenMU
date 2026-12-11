// <copyright file="RolandFirstQuestTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the first quest of Roland the Quest Master.
/// </summary>
[TestFixture]
internal class RolandFirstQuestTest
{
    /// <summary>
    /// The update gives Roland the quest once, also when it's applied twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateAddsTheYetiQuestOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        GameConfiguration gameConfiguration;
        using (var context = contextProvider.CreateNewContext())
        {
            gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        }

        var update = new RolandFirstQuestUpdatePlugIn();
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);

        var roland = gameConfiguration.Monsters.Single(m => m.Number == 385);
        var quest = roland.Quests.Single();
        Assert.That(quest.Group, Is.EqualTo(30));
        Assert.That(quest.Repeatable, Is.False);
        Assert.That(quest.RequiredMonsterKills.Single().Monster?.Number, Is.EqualTo(20));
        Assert.That(quest.RequiredMonsterKills.Single().MinimumNumber, Is.EqualTo(5));
        Assert.That(quest.Rewards.Select(r => r.RewardType), Is.EquivalentTo(new[] { QuestRewardType.Money, QuestRewardType.Experience }));
    }
}
