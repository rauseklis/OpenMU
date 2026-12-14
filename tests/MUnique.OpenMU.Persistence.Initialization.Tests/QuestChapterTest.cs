// <copyright file="QuestChapterTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which adds the quests of all resets to Roland.
/// </summary>
[TestFixture]
internal class QuestChapterTest
{
    private const short RolandNumber = 385;

    /// <summary>
    /// Applying the update twice still gives exactly 230 quests, seven of them bonus bosses.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AppliesAllQuestsOnceAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var update = new QuestChapterOneUpdatePlugIn();

        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var quests = ChapterQuests(configuration);
        Assert.That(quests, Has.Count.EqualTo(230));
        Assert.That(quests.Count(q => q.Group == 101), Is.EqualTo(7));
    }

    /// <summary>
    /// Every quest is limited to its resets and waits for the server to work out its kills.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuestsHaveResetWindowsAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var quests = ChapterQuests(configuration);
        Assert.That(quests.All(q => q.LimitedToResets), Is.True);
        Assert.That(quests.Count(q => q.MinimumResets <= 0 && q.MaximumResets >= 0), Is.EqualTo(60));
        Assert.That(quests.Count(q => q.MinimumResets <= 50 && q.MaximumResets >= 50), Is.EqualTo(140));
        Assert.That(quests.All(q => q.MinimumCharacterLevel == 20 && q.MaximumCharacterLevel == 0), Is.True);
        Assert.That(quests.All(q => q.StartingNumber == q.Number - 1 && q.RefuseNumber == q.Number + 1), Is.True);
        Assert.That(quests.Count(q => q.RequiresPreviousQuest), Is.EqualTo(222));
        Assert.That(quests.SelectMany(q => q.RequiredMonsterKills).Select(k => k.MinimumNumber), Has.All.EqualTo(1));
    }

    /// <summary>
    /// The items are jewels and boxes of Kundun, paid once per account; the tenth Devias quest gives a box +1.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ItemRewardsAreJewelsAndBoxesAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var quests = ChapterQuests(configuration).OrderBy(q => q.Number).ToList();
        var rewards = quests.SelectMany(q => q.Rewards).ToList();
        var items = rewards.Where(r => r.RewardType == QuestRewardType.Item).ToList();
        Assert.That(items.All(r => r.OncePerAccount), Is.True);
        Assert.That(items.Where(r => r.ItemReward!.Definition!.Group != 14 || r.ItemReward.Definition.Number != 11).Select(r => r.ItemReward!.Definition!.Name.ToString()), Has.All.Contain("Jewel"));
        var box = quests[9].Rewards.Single(r => r.RewardType == QuestRewardType.Item).ItemReward!;
        Assert.That((box.Definition!.Group, box.Definition.Number, box.Level), Is.EqualTo(((byte)14, (short)11, (byte)8)));
        Assert.That(rewards.Where(r => r.RewardType != QuestRewardType.Item).Any(r => r.OncePerAccount), Is.False);
        Assert.That(quests[2].Rewards.Single(r => r.RewardType == QuestRewardType.Levels).Value, Is.EqualTo(10));
    }

    private static List<QuestDefinition> ChapterQuests(GameConfiguration configuration)
    {
        return configuration.Monsters.Single(m => m.Number == RolandNumber).Quests.Where(q => q.Group is 100 or 101).ToList();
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
