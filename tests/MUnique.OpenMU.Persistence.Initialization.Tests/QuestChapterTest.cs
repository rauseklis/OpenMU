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
/// Tests the update which adds the 140 quests of chapter one to Roland.
/// </summary>
[TestFixture]
internal class QuestChapterTest
{
    private const short RolandNumber = 385;

    /// <summary>
    /// Applying the update twice still gives exactly 140 quests.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AppliesTheWholeChapterOnceAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var update = new QuestChapterOneUpdatePlugIn();

        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        Assert.That(ChapterQuests(configuration), Has.Count.EqualTo(140));
    }

    /// <summary>
    /// The quests are only for characters without resets, and form one sequence in one group.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChapterQuestsAreLimitedToZeroResetsAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var quests = ChapterQuests(configuration);
        Assert.That(quests.All(q => q.LimitedToResets && q.MinimumResets == 0 && q.MaximumResets == 0), Is.True);
        Assert.That(quests.Select(q => q.Group).Distinct(), Is.EqualTo(new short[] { 100 }));
        Assert.That(quests.All(q => q.MinimumCharacterLevel == 20 && q.MaximumCharacterLevel == 0), Is.True);
        Assert.That(quests.All(q => q.StartingNumber == q.Number - 1 && q.RefuseNumber == q.Number + 1), Is.True);
        Assert.That(quests.Count(q => q.RequiresPreviousQuest), Is.EqualTo(139));
    }

    /// <summary>
    /// The gold quest needs a party of five with five different classes.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task GoldQuestHasPartyAndClassRequirementAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var gold = ChapterQuests(configuration).OrderBy(q => q.Number).Last();
        Assert.That(gold.RequiredPartySize, Is.EqualTo(5));
        Assert.That(gold.RequiredDistinctClasses, Is.EqualTo(5));
        Assert.That(gold.RequiredMonsterKills, Is.Not.Empty);
    }

    /// <summary>
    /// Valuables are real jewels and are paid once per account; stat points and zen are not.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ValuablesAreJewelsPaidOncePerAccountAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var rewards = ChapterQuests(configuration).SelectMany(q => q.Rewards).ToList();
        var items = rewards.Where(r => r.RewardType == QuestRewardType.Item).ToList();
        Assert.That(items, Is.Not.Empty);
        Assert.That(items.All(r => r.OncePerAccount && r.ItemReward?.Definition?.Name.ToString()?.Contains("Jewel", StringComparison.Ordinal) == true), Is.True);
        Assert.That(rewards.Where(r => r.RewardType != QuestRewardType.Item).Any(r => r.OncePerAccount), Is.False);
        Assert.That(rewards.Count(r => r.RewardType == QuestRewardType.LevelUpPoints), Is.InRange(10, 12));
    }

    /// <summary>
    /// A fast server (500x) gets the same quests with fewer kills.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FastServerNeedsFewerKillsAsync()
    {
        var (slowProvider, slowConfiguration) = await CreateAsync().ConfigureAwait(false);
        var (fastProvider, fastConfiguration) = await CreateAsync().ConfigureAwait(false);
        slowConfiguration.ExperienceRate = 5;
        fastConfiguration.ExperienceRate = 500;

        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(slowProvider.CreateNewContext(), slowConfiguration).ConfigureAwait(false);
        await new QuestChapterOneUpdatePlugIn().ApplyUpdateAsync(fastProvider.CreateNewContext(), fastConfiguration).ConfigureAwait(false);

        var slow = ChapterQuests(slowConfiguration).Sum(q => q.RequiredMonsterKills.Sum(k => k.MinimumNumber));
        var fast = ChapterQuests(fastConfiguration).Sum(q => q.RequiredMonsterKills.Sum(k => k.MinimumNumber));
        Assert.That(fast, Is.LessThan(slow));
    }

    private static List<QuestDefinition> ChapterQuests(GameConfiguration configuration)
    {
        return configuration.Monsters.Single(m => m.Number == RolandNumber).Quests.Where(q => q.Group == 100).ToList();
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
