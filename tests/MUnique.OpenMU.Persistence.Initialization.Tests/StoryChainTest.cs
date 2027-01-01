// <copyright file="StoryChainTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which adds the first chapters of the story chain to Roland.
/// </summary>
[TestFixture]
internal class StoryChainTest
{
    private const short RolandNumber = 385;

    private const short StoryChainGroup = 102;

    private const short StoryEventGroup = 103;

    private GameConfiguration _configuration = null!;

    /// <summary>
    /// Creates the data once, with the update applied twice.
    /// </summary>
    /// <returns>The task.</returns>
    [OneTimeSetUp]
    public async Task SetUpAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        this._configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var update = new StoryChainUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), this._configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), this._configuration).ConfigureAwait(false);
    }

    private static bool IsStoryItem(ItemDefinition item) => item.Group == 14 && item.Number is >= 200 and <= 359;

    private static int CountChainQuests(GameConfiguration configuration)
        => configuration.Monsters.Single(m => m.Number == RolandNumber).Quests.Count(q => q.Group == StoryChainGroup);

    private List<QuestDefinition> Quests => this._configuration.Monsters.Single(m => m.Number == RolandNumber)
        .Quests.Where(q => q.Group == StoryChainGroup).OrderBy(q => q.Number).ToList();

    private List<QuestDefinition> EventQuests => this._configuration.Monsters.Single(m => m.Number == RolandNumber)
        .Quests.Where(q => q.Group == StoryEventGroup).OrderBy(q => q.Number).ToList();

    /// <summary>
    /// A new database has the chain right away: it records all updates as installed without running them.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ANewDatabaseHasTheChainAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);

        Assert.That(await StoryChainInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "the update counts as installed");

        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        Assert.That(CountChainQuests(configuration), Is.EqualTo(250));
    }

    /// <summary>
    /// A database which exists already gets the chain at the start of the server, once.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheServerStartInstallsTheChainOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using (var context = provider.CreateNewContext())
        {
            var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
            var roland = configuration.Monsters.Single(m => m.Number == RolandNumber);
            foreach (var quest in roland.Quests.Where(q => q.Group == StoryChainGroup).ToList())
            {
                roland.Quests.Remove(quest);
                await context.DeleteAsync(quest).ConfigureAwait(false);
            }

            foreach (var item in configuration.Items.Where(IsStoryItem).ToList())
            {
                configuration.Items.Remove(item);
                await context.DeleteAsync(item).ConfigureAwait(false);
            }

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.StoryChain).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await StoryChainInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await StoryChainInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        var reloadedConfiguration = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        Assert.That(CountChainQuests(reloadedConfiguration), Is.EqualTo(250));
        Assert.That(reloadedConfiguration.Items.Count(IsStoryItem), Is.EqualTo(160), "the items are created with the quests");
    }

    /// <summary>
    /// Applying the update twice still gives exactly the quests of five chapters.
    /// </summary>
    [Test]
    public void AddsTheQuestsOnce()
    {
        var quests = this.Quests;

        Assert.That(quests.Select(q => (int)q.Number), Is.EqualTo(Enumerable.Range(1, 250).Select(n => (3 * n) - 2)));
        Assert.That(quests.All(q => q.StartingNumber == q.Number - 1 && q.RefuseNumber == q.Number + 1), Is.True);
        Assert.That(quests.All(q => !q.LimitedToResets && q.MaximumResets == 0), Is.True);
        Assert.That(quests.Chunk(50).Select(c => c.Select(q => q.MinimumResets).Distinct().Single()), Is.EqualTo(new[] { 0, 0, 1, 2, 3 }));
        Assert.That(quests.All(q => q.RequiredPartySize == 0 && !q.Repeatable && q.MinimumCharacterLevel == 1), Is.True);
        Assert.That(quests.Select(q => q.Name.ToString()), Is.Unique);
    }

    /// <summary>
    /// Every goal can be met: the monsters appear on a map, the quest items drop from one of them, the events exist.
    /// </summary>
    [Test]
    public void EveryGoalCanBeMet()
    {
        var spawned = this._configuration.Maps.SelectMany(m => m.MonsterSpawns).Select(s => s.MonsterDefinition!.Number).ToHashSet();
        // These come with their invasions instead of living on a map.
        short[] invaders = [43, 44, 53, 54, 55, 78, 79, 135, 413, 1111];
        foreach (var quest in this.Quests.Concat(this.EventQuests))
        {
            Assert.That(quest.RequiredMonsterKills.Count + quest.RequiredItems.Count + quest.RequiredEvents.Count, Is.EqualTo(1), quest.Name.ToString());
            foreach (var kill in quest.RequiredMonsterKills)
            {
                Assert.That(spawned.Contains(kill.Monster!.Number) || invaders.Contains(kill.Monster.Number), Is.True, quest.Name.ToString());
                Assert.That(kill.MinimumNumber, Is.GreaterThan(0));
            }

            foreach (var item in quest.RequiredItems)
            {
                Assert.That(this._configuration.DropItemGroups, Does.Contain(item.DropItemGroup), quest.Name.ToString());
                Assert.That(spawned, Does.Contain(item.DropItemGroup!.Monster!.Number), quest.Name.ToString());
                Assert.That(item.DropItemGroup.PossibleItems, Is.EqualTo(new[] { item.Item }));
            }

            foreach (var requirement in quest.RequiredEvents)
            {
                Assert.That(
                    this._configuration.MiniGameDefinitions.Any(d => d.Type == requirement.EventType && d.GameLevel >= requirement.EventLevel),
                    Is.True,
                    quest.Name.ToString());
            }
        }
    }

    /// <summary>
    /// The gather quests ask for items of their own, so that they can't be used for a class change or passed on.
    /// </summary>
    [Test]
    public void GatherQuestsUseTheirOwnItems()
    {
        var roland = this._configuration.Monsters.Single(m => m.Number == RolandNumber);
        var asked = this.Quests.SelectMany(q => q.RequiredItems).Select(r => r.Item!).Distinct().ToList();

        Assert.That(this._configuration.Items.Count(IsStoryItem), Is.EqualTo(160), "created once, although applied twice");
        Assert.That(asked, Has.Count.EqualTo(40), "one for every gather quest of the five chapters");
        Assert.That(asked, Is.SubsetOf(this._configuration.Items.Where(IsStoryItem)));
        Assert.That(
            this._configuration.Monsters.SelectMany(m => m.Quests).Except(roland.Quests.Where(q => q.Group == StoryChainGroup))
                .SelectMany(q => q.RequiredItems).Select(r => r.Item!).Where(IsStoryItem),
            Is.Empty,
            "no other quest asks for them");
        foreach (var item in asked)
        {
            var name = item.Name.ToString();
            Assert.That(name, Is.Not.Empty);
            Assert.That(item.IsQuestItem && item.IsBoundToCharacter, Is.True, name);
            Assert.That(item.IsTradable || item.IsStorable || item.IsPersonalStoreSellable || item.IsSellableToNpc, Is.False, name);
            var mostAsked = this.Quests.SelectMany(q => q.RequiredItems).Where(r => r.Item == item).Max(r => r.MinimumNumber);
            Assert.That((int)item.Durability, Is.GreaterThanOrEqualTo(mostAsked), name);
            Assert.That(item.DropsFromMonsters, Is.False, name);
        }
    }

    /// <summary>
    /// Each chapter has the mix of quest types of the design.
    /// </summary>
    [Test]
    public void ChaptersHaveTheDesignedMix()
    {
        foreach (var chapter in this.Quests.Chunk(50))
        {
            Assert.That(chapter.Count(q => q.RequiredEvents.Any()), Is.Zero, "events never block the chain");
            Assert.That(chapter.Count(q => q.RequiredItems.Any()), Is.EqualTo(8));
            Assert.That(chapter.Count(q => q.RequiredMonsterKills.Any()), Is.EqualTo(42));
            Assert.That(chapter.All(q => q.SharesKillsWithParty), Is.True, "a party hunts together");
        }
    }

    /// <summary>
    /// The event quests of all chapters are done one after the other, apart from the chain.
    /// </summary>
    [Test]
    public void EventQuestsHaveALineOfTheirOwn()
    {
        var events = this.EventQuests;

        Assert.That(events.Select(q => (int)q.Number), Is.EqualTo(Enumerable.Range(1, 78).Select(n => (3 * n) - 2)));
        Assert.That(events.All(q => q.RequiredEvents.Count + q.RequiredMonsterKills.Count == 1 && !q.Repeatable), Is.True);
        Assert.That(events.Where(q => q.RequiredMonsterKills.Any()).All(q => q.SharesKillsWithParty), Is.True);
        Assert.That(events[0].RequiresPreviousQuest, Is.False);
        Assert.That(events.Skip(1).All(q => q.RequiresPreviousQuest), Is.True);
        Assert.That(events.All(q => q.Rewards.Any(r => r.RewardType == QuestRewardType.HonorPoints && r.Value > 0)), Is.True);
    }

    /// <summary>
    /// Each chapter pays 500 Honour Points more than the one before, from 250 and 750 on.
    /// </summary>
    [Test]
    public void ChapterHonorPointsAreExact()
    {
        var honor = this.Quests.Select(q => q.Rewards.Single(r => r.RewardType == QuestRewardType.HonorPoints).Value).ToList();

        Assert.That(honor.Chunk(50).Select(c => c.Sum()), Is.EqualTo(new[] { 250, 750, 1250, 1750, 2250 }));
        Assert.That(honor, Has.All.GreaterThan(0));
    }

    /// <summary>
    /// Only the first quest of the chain needs no previous one.
    /// </summary>
    [Test]
    public void OnlyTheFirstQuestNeedsNoPrevious()
    {
        var quests = this.Quests;

        Assert.That(quests[0].RequiresPreviousQuest, Is.False);
        Assert.That(quests.Skip(1).All(q => q.RequiresPreviousQuest), Is.True);
    }

    /// <summary>
    /// Stat points go to the hard quests and to Blood Castle.
    /// </summary>
    [Test]
    public void StatPointsGoToTheHardQuests()
    {
        foreach (var chapter in this.Quests.Chunk(50))
        {
            Assert.That(chapter.Select(Points).Where(p => p > 0), Is.EqualTo(new[] { 10, 10, 50, 10, 10, 10, 100 }));
        }

        Assert.That(this.EventQuests.Select(Points).Where(p => p > 0), Is.EqualTo(Enumerable.Repeat(new[] { 10, 10, 10, 20 }, 5).SelectMany(p => p)));
        Assert.That(this.Quests.Concat(this.EventQuests).Sum(Points), Is.EqualTo(1250), "250 a chapter, so at most 500 at one reset");
    }

    /// <summary>
    /// Hunting pays a share of the current level, the hard quests pay whole levels, and a chapter pays 20 million zen.
    /// </summary>
    [Test]
    public void RewardsGrowWithTheCharacter()
    {
        var quests = this.Quests;
        static int Sum(QuestDefinition quest, QuestRewardType type) => quest.Rewards.Where(r => r.RewardType == type).Sum(r => r.Value);
        var events = this.EventQuests;
        var chapters = quests.Chunk(50)
            .Select((chapter, i) => chapter.Concat(i == 0 ? events.Take(14) : events.Skip(14 + ((i - 1) * 16)).Take(16)).ToList())
            .ToList();

        Assert.That(chapters.Select(c => c.Sum(q => Sum(q, QuestRewardType.Money))), Is.All.EqualTo(20_000_000));
        Assert.That(Sum(quests[0], QuestRewardType.ExperienceShare), Is.EqualTo(30));
        Assert.That(Sum(quests[9], QuestRewardType.Levels), Is.EqualTo(1), "a boss");
        Assert.That(Sum(quests[24], QuestRewardType.Levels), Is.EqualTo(3), "a milestone");
        Assert.That(quests.Concat(this.EventQuests).All(q => q.Rewards.Count <= 5), Is.True, "the quest window shows five");
    }

    /// <summary>
    /// A chapter pays seventeen jewels or more, and the second one the grown forms of the Imp and the Guardian Angel.
    /// </summary>
    [Test]
    public void JewelsAndPetsArePaidOncePerAccount()
    {
        var items = this.Quests.Concat(this.EventQuests).SelectMany(q => q.Rewards)
            .Where(r => r.RewardType == QuestRewardType.Item).ToList();
        var names = items.Select(r => r.ItemReward!.Definition!.Name.ToString()!).ToList();

        Assert.That(items.All(r => r.OncePerAccount), Is.True);
        Assert.That(names.Count(n => n.Contains("Jewel")), Is.EqualTo(85), "13 in the chain and 4 in Blood Castle a chapter");
        Assert.That(names.Count(n => n.Contains("Chaos")), Is.EqualTo(25));
        Assert.That(names.Count(n => n.Contains("Creation")), Is.EqualTo(5));
        Assert.That(names, Does.Contain("Demon").And.Contain("Spirit of Guardian"));
    }

    /// <summary>
    /// The rare monsters of Tarkan are asked for fewer pieces, which drop more often.
    /// </summary>
    [Test]
    public void RareMonstersDropMoreOften()
    {
        var items = this.Quests.SelectMany(q => q.RequiredItems).ToDictionary(r => (int)r.DropItemGroup!.Monster!.Number);

        Assert.That((items[59].MinimumNumber, items[59].DropItemGroup!.Chance), Is.EqualTo((5, 0.5)));
        Assert.That((items[63].MinimumNumber, items[63].DropItemGroup!.Chance), Is.EqualTo((3, 1.0)));
        Assert.That(items[62].DropItemGroup!.Chance, Is.EqualTo(0.05));
    }

    /// <summary>
    /// From chapter 3 on, a monster which is hunted again asks for clearly more kills.
    /// </summary>
    [Test]
    public void RepeatedHuntsStepUp()
    {
        foreach (var chapter in this.Quests.Chunk(50).Skip(2))
        {
            var hunts = chapter.Where(q => q.Rewards.Any(r => r.RewardType == QuestRewardType.ExperienceShare) && q.RequiredMonsterKills.Any())
                .Select(q => q.RequiredMonsterKills.Single()).ToList();
            foreach (var (previous, next) in hunts.Zip(hunts.Skip(1)).Where(p => p.First.Monster == p.Second.Monster))
            {
                Assert.That(next.MinimumNumber - previous.MinimumNumber, Is.GreaterThanOrEqualTo(100), next.Monster!.Designation.ToString());
            }
        }
    }

    /// <summary>
    /// A database which has the old kill counts gets the new ones at the start of the server, once; chapters 1 and 2 stay as they are.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheServerStartStepsUpInstalledHuntsOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        var expected = this.Quests[100].RequiredMonsterKills.Single().MinimumNumber;
        using (var context = provider.CreateNewContext())
        {
            var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
            var quests = configuration.Monsters.Single(m => m.Number == RolandNumber).Quests.Where(q => q.Group == StoryChainGroup).OrderBy(q => q.Number).ToList();
            quests[0].RequiredMonsterKills.Single().MinimumNumber = 7;
            quests[100].RequiredMonsterKills.Single().MinimumNumber = 7;
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.StoryRepeatHunts).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await StoryRepeatHuntsInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await StoryRepeatHuntsInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        var reloadedConfiguration = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var chain = reloadedConfiguration.Monsters.Single(m => m.Number == RolandNumber).Quests.Where(q => q.Group == StoryChainGroup).OrderBy(q => q.Number).ToList();
        Assert.That(chain[100].RequiredMonsterKills.Single().MinimumNumber, Is.EqualTo(expected));
        Assert.That(chain[0].RequiredMonsterKills.Single().MinimumNumber, Is.EqualTo(7), "chapter 1 is left alone");
    }

    private static int Points(QuestDefinition quest)
        => quest.Rewards.Where(r => r.RewardType == QuestRewardType.LevelUpPoints).Sum(r => r.Value);
}
