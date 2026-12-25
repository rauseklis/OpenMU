// <copyright file="QuestUpgradeTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Character;
using MUnique.OpenMU.Interfaces;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the reset requirement, the quest order, the stat point reward, party quests and event quests.
/// </summary>
[TestFixture]
public class QuestUpgradeTests
{
    /// <summary>
    /// A quest is only offered when the number of resets is in its range.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ResetsDecideWhichQuestsAreOfferedAsync()
    {
        var (player, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var beginner = CreateQuest(1);
        beginner.MaximumResets = 2;
        var veteran = CreateQuest(2);
        veteran.MinimumResets = 5;
        npc.Quests.Add(beginner);
        npc.Quests.Add(veteran);

        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { beginner }));

        await new QuestStartAction().StartQuestAsync(player, 2, 1).ConfigureAwait(false);
        Assert.That(player.SelectedCharacter!.QuestStates.FirstOrDefault()?.ActiveQuest, Is.Null);

        player.Attributes![Stats.Resets] = 5;
        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { veteran }));
    }

    /// <summary>
    /// A running quest stays listed after a reset, even if the character no longer meets its requirements.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RunningQuestStaysListedAfterAResetAsync()
    {
        var (player, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var quest = CreateQuest(1);
        quest.MaximumResets = 1;
        npc.Quests.Add(quest);
        StartDirectly(player, quest);
        player.Attributes![Stats.Resets] = 2;

        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { quest }));
    }

    /// <summary>
    /// A quest which requires the previous one can't be started before that is finished.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChainQuestNeedsThePreviousOneAsync()
    {
        var (player, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var first = CreateQuest(1);
        var second = CreateQuest(1, 2);
        second.RequiresPreviousQuest = true;
        npc.Quests.Add(first);
        npc.Quests.Add(second);
        var action = new QuestStartAction();

        await action.StartQuestAsync(player, 1, 2).ConfigureAwait(false);
        var state = player.SelectedCharacter!.QuestStates.Single();
        Assert.That(state.ActiveQuest, Is.Null);

        state.LastFinishedQuest = first;
        await action.StartQuestAsync(player, 1, 2).ConfigureAwait(false);
        Assert.That(state.ActiveQuest, Is.SameAs(second));
    }

    /// <summary>
    /// The quest master lists the whole chain in order, also the quests which are not open yet, but only the next one can be started.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuestMasterListsTheWholeChainButOnlyTheNextCanBeStartedAsync()
    {
        var (player, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        npc.Number = PlayerQuestExtensions.QuestMasterNpcNumber;
        var first = CreateQuest(QuestScaling.StoryChainGroup, 1);
        var second = CreateQuest(QuestScaling.StoryChainGroup, 4);
        second.RequiresPreviousQuest = true;
        var third = CreateQuest(QuestScaling.StoryChainGroup, 7);
        third.RequiresPreviousQuest = true;
        npc.Quests.Add(third);
        npc.Quests.Add(first);
        npc.Quests.Add(second);
        first.QuestGiver = npc;
        second.QuestGiver = npc;
        third.QuestGiver = npc;
        var action = new QuestStartAction();

        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { first, second, third }));

        await action.StartQuestAsync(player, QuestScaling.StoryChainGroup, 4).ConfigureAwait(false);
        Assert.That(player.SelectedCharacter!.QuestStates.FirstOrDefault()?.ActiveQuest, Is.Null);

        await action.StartQuestAsync(player, QuestScaling.StoryChainGroup, 1).ConfigureAwait(false);
        var state = player.SelectedCharacter!.QuestStates.Single();
        Assert.That(state.ActiveQuest, Is.SameAs(first));
        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { first, second, third }));

        state.ActiveQuest = null;
        state.LastFinishedQuest = first;
        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { second, third }));

        await action.StartQuestAsync(player, QuestScaling.StoryChainGroup, 7).ConfigureAwait(false);
        Assert.That(state.ActiveQuest, Is.Null);
        await action.StartQuestAsync(player, QuestScaling.StoryChainGroup, 4).ConfigureAwait(false);
        Assert.That(state.ActiveQuest, Is.SameAs(second));
    }

    /// <summary>
    /// The level of the character doesn't matter for a quest without a level range, only the order does.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuestWithoutLevelRangeIsOpenToEveryLevelAsync()
    {
        var (player, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        npc.Number = PlayerQuestExtensions.QuestMasterNpcNumber;
        var quest = CreateQuest(QuestScaling.StoryChainGroup, 1);
        quest.MinimumCharacterLevel = 1;
        quest.MaximumCharacterLevel = 0;
        npc.Quests.Add(quest);
        player.Attributes![Stats.Level] = 400;

        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { quest }));
    }

    /// <summary>
    /// Stat points from a quest are added at once and remembered, so that a reset can give them back.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuestStatPointsAreRememberedAsync()
    {
        var (player, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var quest = CreateQuest(1);
        quest.Rewards.Add(new BasicModel.QuestReward { Id = Guid.NewGuid(), RewardType = QuestRewardType.LevelUpPoints, Value = 25 });
        StartDirectly(player, quest);
        var before = player.SelectedCharacter!.LevelUpPoints;

        await new QuestCompletionAction().CompleteQuestAsync(player, 1, 1).ConfigureAwait(false);

        Assert.That(player.SelectedCharacter.LevelUpPoints, Is.EqualTo(before + 25));
        Assert.That(player.SelectedCharacter.QuestStatPoints, Is.EqualTo(25));
    }

    /// <summary>
    /// An event quest counts the right event and level only, and can't be completed before it's done often enough.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task EventQuestCountsTheRequiredEventAsync()
    {
        var (player, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var quest = CreateQuest(1);
        quest.RequiredEvents.Add(new BasicModel.QuestEventRequirement { Id = Guid.NewGuid(), EventType = MiniGameType.BloodCastle, EventLevel = 3, MinimumNumber = 2 });
        var state = StartDirectly(player, quest);

        await QuestProgressTracker.AddEventCompletionAsync([player], MiniGameType.BloodCastle, 2).ConfigureAwait(false);
        await QuestProgressTracker.AddEventCompletionAsync([player], MiniGameType.DevilSquare, 3).ConfigureAwait(false);
        Assert.That(state.EventStates, Is.Empty);

        await QuestProgressTracker.AddEventCompletionAsync([player], MiniGameType.BloodCastle, 3).ConfigureAwait(false);
        await new QuestCompletionAction().CompleteQuestAsync(player, 1, 1).ConfigureAwait(false);
        Assert.That(state.ActiveQuest, Is.SameAs(quest), "Completed after only one of two events.");

        await QuestProgressTracker.AddEventCompletionAsync([player], MiniGameType.BloodCastle, 3).ConfigureAwait(false);
        await new QuestCompletionAction().CompleteQuestAsync(player, 1, 1).ConfigureAwait(false);
        Assert.That(state.ActiveQuest, Is.Null);
        Assert.That(state.LastFinishedQuest, Is.SameAs(quest));
    }

    /// <summary>
    /// A normal quest counts the kill for the killer only; a party quest counts it for the whole nearby party,
    /// but only when the party is big enough.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task KillsAreSharedOnPartyQuestsOnlyAsync()
    {
        var (killer, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var member = await PlayerTestHelper.CreatePlayerAsync(killer.GameContext).ConfigureAwait(false);
        GiveQuestLog(member);
        var party = new Party(new PartyManager(5, new NullLogger<Party>()), 5, new NullLogger<Party>());
        await party.AddAsync(killer).ConfigureAwait(false);
        await party.AddAsync(member).ConfigureAwait(false);
        await killer.AddObserverAsync(member).ConfigureAwait(false);
        killer.IsAlive = true;
        member.IsAlive = true;
        var monster = new BasicModel.MonsterDefinition { Id = Guid.NewGuid() };

        var normal = CreateKillQuest(1, monster, 0);
        var pair = CreateKillQuest(2, monster, 2);
        var gold = CreateKillQuest(3, monster, 5);
        var killerStates = new[] { normal, pair, gold }.Select(q => StartDirectly(killer, q)).ToList();
        var memberStates = new[] { normal, pair, gold }.Select(q => StartDirectly(member, q)).ToList();

        await QuestProgressTracker.AddMonsterKillAsync(killer, monster, (_, _, _, _) => ValueTask.CompletedTask).ConfigureAwait(false);

        Assert.That(killerStates.Select(Kills), Is.EqualTo(new[] { 1, 1, 0 }));
        Assert.That(memberStates.Select(Kills), Is.EqualTo(new[] { 0, 1, 0 }));
    }

    /// <summary>
    /// The quest item of a party quest only drops when the party is big enough.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PartyQuestItemNeedsThePartyToDropAsync()
    {
        var (player, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var drop = new BasicModel.DropItemGroup { Id = Guid.NewGuid() };
        var quest = CreateQuest(1);
        quest.RequiredPartySize = 5;
        quest.RequiredItems.Add(new BasicModel.QuestItemRequirement { Id = Guid.NewGuid(), DropItemGroup = drop, MinimumNumber = 1 });
        StartDirectly(player, quest);

        Assert.That(player.SelectedCharacter!.GetQuestDropItemGroups(), Is.Empty);
        Assert.That(player.SelectedCharacter!.GetQuestDropItemGroups(4), Is.Empty);
        Assert.That(player.SelectedCharacter!.GetQuestDropItemGroups(5), Is.EqualTo(new[] { drop }));
    }

    /// <summary>
    /// A chapter quest of a limited reset range is only for exactly that range, also when the maximum is 0.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ChapterOneQuestIsOnlyForZeroResetsAsync()
    {
        var (player, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var chapterOne = CreateQuest(100);
        chapterOne.LimitedToResets = true;
        chapterOne.MinimumResets = 0;
        chapterOne.MaximumResets = 0;
        var oldStyle = CreateQuest(101);

        player.Attributes![Stats.Resets] = 0;
        Assert.That(player.MeetsRequirementsOf(chapterOne), Is.True);

        player.Attributes[Stats.Resets] = 1;
        Assert.That(player.MeetsRequirementsOf(chapterOne), Is.False);

        player.Attributes[Stats.Resets] = 5;
        Assert.That(player.MeetsRequirementsOf(oldStyle), Is.True, "without the flag, a maximum of 0 still means no limit");
    }

    /// <summary>
    /// A reset starts the sets anew: the quests of the quest master and their progress are gone, the stat points stay.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ResetCleanupClearsTheQuestSetsAndKeepsTheStatPointsAsync()
    {
        var (player, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var chapter = CreateQuest(100, 4);
        chapter.LimitedToResets = true;
        var oldStyle = CreateQuest(0);
        var chapterState = StartDirectly(player, chapter);
        chapterState.LastFinishedQuest = CreateQuest(100);
        chapterState.RequirementStates.Add(new BasicModel.QuestMonsterKillRequirementState { Id = Guid.NewGuid(), KillCount = 7 });
        var bonusState = StartDirectly(player, CreateQuest(101));
        bonusState.LastFinishedQuest = CreateQuest(101);
        var oldState = StartDirectly(player, oldStyle);
        oldState.LastFinishedQuest = oldStyle;
        player.SelectedCharacter!.QuestStatPoints = 120;
        player.SelectedCharacter.LevelUpPoints = 900;
        player.Attributes![Stats.Resets] = 1;

        await QuestResetCleanup.ApplyAsync(player).ConfigureAwait(false);

        Assert.That(new[] { chapterState.ActiveQuest, chapterState.LastFinishedQuest, bonusState.ActiveQuest, bonusState.LastFinishedQuest }, Is.All.Null);
        Assert.That(chapterState.RequirementStates, Is.Empty);
        Assert.That(oldState.ActiveQuest, Is.EqualTo(oldStyle), "the quests of other groups keep running");
        Assert.That(oldState.LastFinishedQuest, Is.EqualTo(oldStyle));
        Assert.That(player.SelectedCharacter.QuestStatPoints, Is.EqualTo(120));
        Assert.That(player.SelectedCharacter.LevelUpPoints, Is.EqualTo(900), "the normal points are not touched by the cleanup");
    }

    /// <summary>
    /// A gold party quest counts only when five different base classes are nearby.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FiveDifferentBaseClassesCountForGoldQuestAsync()
    {
        var (killer, monster, quest, states) = await CreateGoldPartyAsync(new[] { "Wizard", "Knight", "Elf", "Gladiator", "Lord" }).ConfigureAwait(false);

        await QuestProgressTracker.AddMonsterKillAsync(killer, monster, (_, _, _, _) => ValueTask.CompletedTask).ConfigureAwait(false);

        Assert.That(states.Select(Kills), Is.EqualTo(new[] { 1, 1, 1, 1, 1 }));
    }

    /// <summary>
    /// A class and its evolution are one base class, so four classes plus a duplicate evolution don't count.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TwoEvolutionsOfOneClassCountOnceAsync()
    {
        var (killer, monster, quest, states) = await CreateGoldPartyAsync(new[] { "Wizard", "Soul Master", "Elf", "Gladiator", "Lord" }).ConfigureAwait(false);
        await QuestProgressTracker.AddMonsterKillAsync(killer, monster, (_, _, _, _) => ValueTask.CompletedTask).ConfigureAwait(false);

        Assert.That(states.Select(Kills), Is.EqualTo(new[] { 0, 0, 0, 0, 0 }));
        Mock.Get(killer.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!).Verify(
            v => v.ShowMessageAsync(It.Is<string>(m => m.Contains("different classes")), MessageType.BlueNormal),
            Times.AtLeastOnce);
    }

    /// <summary>
    /// A reward marked as once per account is paid to the first character only; the other rewards are paid again.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SecondCharacterOfAccountGetsNoValuableAgainAsync()
    {
        var (first, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var quest = CreateQuest(1);
        quest.Rewards.Add(new BasicModel.QuestReward { Id = Guid.NewGuid(), RewardType = QuestRewardType.LevelUpPoints, Value = 100, OncePerAccount = true });
        quest.Rewards.Add(new BasicModel.QuestReward { Id = Guid.NewGuid(), RewardType = QuestRewardType.LevelUpPoints, Value = 25 });
        var second = await PlayerTestHelper.CreatePlayerAsync(first.GameContext).ConfigureAwait(false);
        GiveQuestLog(second);
        second.Account = first.Account;
        StartDirectly(first, quest);
        StartDirectly(second, quest);

        await new QuestCompletionAction().CompleteQuestAsync(first, 1, 1).ConfigureAwait(false);
        await new QuestCompletionAction().CompleteQuestAsync(second, 1, 1).ConfigureAwait(false);

        Assert.That(first.SelectedCharacter!.QuestStatPoints, Is.EqualTo(125));
        Assert.That(second.SelectedCharacter!.QuestStatPoints, Is.EqualTo(25), "only the 25 points of the character bound reward are paid; the 100 of the valuable are not");
    }

    /// <summary>
    /// The valuables of the quest master's sets are paid once per account in each reset.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ValuablesOfTheSetsArePaidOncePerAccountAndResetAsync()
    {
        var (first, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var quest = CreateQuest(100);
        quest.Rewards.Add(new BasicModel.QuestReward { Id = Guid.NewGuid(), RewardType = QuestRewardType.LevelUpPoints, Value = 100, OncePerAccount = true });
        var characters = new List<Player> { first };
        foreach (var resets in new[] { 0, 1 })
        {
            var other = await PlayerTestHelper.CreatePlayerAsync(first.GameContext).ConfigureAwait(false);
            GiveQuestLog(other);
            other.Account = first.Account;
            other.Attributes![Stats.Resets] = resets;
            characters.Add(other);
        }

        foreach (var character in characters)
        {
            StartDirectly(character, quest);
            await new QuestCompletionAction().CompleteQuestAsync(character, 100, 1).ConfigureAwait(false);
        }

        Assert.That(characters.Select(c => c.SelectedCharacter!.QuestStatPoints), Is.EqualTo(new[] { 100, 0, 100 }), "reset 0, reset 0 again, reset 1");
    }

    /// <summary>
    /// A different account gets the valuable of the same quest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DifferentAccountStillGetsTheValuableAsync()
    {
        var (first, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var second = await PlayerTestHelper.CreatePlayerAsync(first.GameContext).ConfigureAwait(false);
        GiveQuestLog(second);
        var quest = CreateQuest(1);
        quest.Rewards.Add(new BasicModel.QuestReward { Id = Guid.NewGuid(), RewardType = QuestRewardType.LevelUpPoints, Value = 100, OncePerAccount = true });
        StartDirectly(first, quest);
        StartDirectly(second, quest);

        await new QuestCompletionAction().CompleteQuestAsync(first, 1, 1).ConfigureAwait(false);
        await new QuestCompletionAction().CompleteQuestAsync(second, 1, 1).ConfigureAwait(false);

        Assert.That(second.SelectedCharacter!.QuestStatPoints, Is.EqualTo(100));
    }

    private static int Kills(CharacterQuestState state) => state.RequirementStates.FirstOrDefault()?.KillCount ?? 0;

    private static async Task<(Player Killer, BasicModel.MonsterDefinition Monster, BasicModel.QuestDefinition Quest, List<CharacterQuestState> States)> CreateGoldPartyAsync(string[] classNames)
    {
        var (killer, _) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var classes = killer.GameContext.Configuration.CharacterClasses;
        var wizard = new BasicModel.CharacterClass { Id = Guid.NewGuid(), Name = "Wizard" };
        var soulMaster = new BasicModel.CharacterClass { Id = Guid.NewGuid(), Name = "Soul Master" };
        wizard.NextGenerationClass = soulMaster;
        classes.Add(wizard);
        classes.Add(soulMaster);
        foreach (var name in new[] { "Knight", "Elf", "Gladiator", "Lord" })
        {
            classes.Add(new BasicModel.CharacterClass { Id = Guid.NewGuid(), Name = name });
        }

        var party = new Party(new PartyManager(5, new NullLogger<Party>()), 5, new NullLogger<Party>());
        var monster = new BasicModel.MonsterDefinition { Id = Guid.NewGuid() };
        var quest = CreateKillQuest(5, monster, 5);
        quest.RequiredDistinctClasses = 5;
        var states = new List<CharacterQuestState>();
        for (var i = 0; i < classNames.Length; i++)
        {
            var player = i == 0 ? killer : await PlayerTestHelper.CreatePlayerAsync(killer.GameContext).ConfigureAwait(false);
            if (i > 0)
            {
                GiveQuestLog(player);
            }

            player.SelectedCharacter!.CharacterClass = classes.First(c => c.Name == classNames[i]);
            player.IsAlive = true;
            await party.AddAsync(player).ConfigureAwait(false);
            if (i > 0)
            {
                await killer.AddObserverAsync(player).ConfigureAwait(false);
            }

            states.Add(StartDirectly(player, quest));
        }

        return (killer, monster, quest, states);
    }

    private static BasicModel.QuestDefinition CreateQuest(short group, short number = 1) => new() { Id = Guid.NewGuid(), Group = group, Number = number };

    private static BasicModel.QuestDefinition CreateKillQuest(short group, MonsterDefinition monster, int partySize)
    {
        var quest = CreateQuest(group);
        quest.RequiredPartySize = partySize;
        quest.RequiredMonsterKills.Add(new BasicModel.QuestMonsterKillRequirement { Id = Guid.NewGuid(), Monster = monster, MinimumNumber = 10 });
        return quest;
    }

    private static CharacterQuestState StartDirectly(Player player, QuestDefinition quest)
    {
        var state = new BasicModel.CharacterQuestState { Id = Guid.NewGuid(), Group = quest.Group, ActiveQuest = quest };
        player.SelectedCharacter!.QuestStates.Add(state);
        return state;
    }

    private static void GiveQuestLog(Player player)
    {
        var questStates = new List<CharacterQuestState>();
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(questStates);
    }

    private static async Task<(Player Player, BasicModel.MonsterDefinition Npc)> CreatePlayerAtNpcAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        GiveQuestLog(player);
        var npc = new BasicModel.MonsterDefinition();
        player.OpenedNpc = new NonPlayerCharacter(null!, npc, null!);
        return (player, npc);
    }
}
