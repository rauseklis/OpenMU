// <copyright file="QuestChainTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the rules of the one quest chain of the quest master.
/// </summary>
[TestFixture]
public class QuestChainTests
{
    /// <summary>
    /// The quests of the sets which the quest master had before are not offered anymore.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OnlyTheStoryChainIsOfferedByRolandAsync()
    {
        var (player, _, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var old = CreateQuest(npc, 100, 1);
        var bonus = CreateQuest(npc, 101, 1);
        var chain = CreateQuest(npc, QuestScaling.StoryChainGroup, 1);

        Assert.That(player.GetQuestListOfOpenedNpc(), Is.EqualTo(new[] { chain }));
        Assert.That(player.MeetsRequirementsOf(old), Is.False);
        Assert.That(player.MeetsRequirementsOf(bonus), Is.False);
    }

    /// <summary>
    /// The progress of the chain stays when the character resets.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AResetKeepsTheChainProgressAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var first = CreateQuest(npc, QuestScaling.StoryChainGroup, 1);
        var second = CreateQuest(npc, QuestScaling.StoryChainGroup, 2);
        var state = new BasicModel.CharacterQuestState { Group = QuestScaling.StoryChainGroup, LastFinishedQuest = first, ActiveQuest = second };
        var progress = new BasicModel.QuestMonsterKillRequirementState { KillCount = 3 };
        state.RequirementStates.Add(progress);
        questStates.Add(state);
        player.Attributes![Stats.Resets] = 1;

        await QuestResetCleanup.ApplyAsync(player).ConfigureAwait(false);

        Assert.That(state.LastFinishedQuest, Is.SameAs(first));
        Assert.That(state.ActiveQuest, Is.SameAs(second));
        Assert.That(state.RequirementStates.Single().KillCount, Is.EqualTo(3));
    }

    /// <summary>
    /// A chapter opens with its reset count and doesn't close again.
    /// </summary>
    /// <param name="resets">The resets of the character.</param>
    /// <param name="expected">Whether the quest is met.</param>
    /// <returns>The task.</returns>
    [TestCase(0, false)]
    [TestCase(1, true)]
    [TestCase(60, true)]
    public async Task AChapterWaitsForItsResetsAsync(int resets, bool expected)
    {
        var (player, _, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var quest = CreateQuest(npc, QuestScaling.StoryChainGroup, 1);
        quest.MinimumResets = 1;
        player.Attributes![Stats.Resets] = resets;

        Assert.That(player.MeetsRequirementsOf(quest), Is.EqualTo(expected));
    }

    /// <summary>
    /// A boss kill counts for a party member nearby, also when the quest needs no party. A hunting kill counts for
    /// the killer only, and a member who doesn't see the killer gets nothing.
    /// </summary>
    /// <param name="shared">Whether the quest shares its kills.</param>
    /// <param name="nearby">Whether the member is near the killer.</param>
    /// <param name="expected">The kills which the member gets.</param>
    /// <returns>The task.</returns>
    [TestCase(true, true, 1)]
    [TestCase(true, false, 0)]
    [TestCase(false, true, 0)]
    public async Task BossKillsAreSharedWithTheNearbyPartyAsync(bool shared, bool nearby, int expected)
    {
        var (killer, killerStates, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var member = await PlayerTestHelper.CreatePlayerAsync(killer.GameContext).ConfigureAwait(false);
        var memberStates = new List<CharacterQuestState>();
        Mock.Get(member.SelectedCharacter!).Setup(c => c.QuestStates).Returns(memberStates);
        var party = new Party(new PartyManager(5, new NullLogger<Party>()), 5, new NullLogger<Party>());
        await party.AddAsync(killer).ConfigureAwait(false);
        await party.AddAsync(member).ConfigureAwait(false);
        // Who is nearby is who sees the killer; the test players see each other from the start.
        await killer.AddObserverAsync(member).ConfigureAwait(false);
        if (!nearby)
        {
            await killer.RemoveObserverAsync(member).ConfigureAwait(false);
        }

        killer.IsAlive = true;
        member.IsAlive = true;
        var monster = new BasicModel.MonsterDefinition { Id = Guid.NewGuid() };
        var quest = CreateQuest(npc, QuestScaling.StoryChainGroup, 1);
        quest.SharesKillsWithParty = shared;
        quest.RequiredMonsterKills.Add(new BasicModel.QuestMonsterKillRequirement { Id = Guid.NewGuid(), Monster = monster, MinimumNumber = 10 });
        killerStates.Add(new BasicModel.CharacterQuestState { Group = quest.Group, ActiveQuest = quest });
        memberStates.Add(new BasicModel.CharacterQuestState { Group = quest.Group, ActiveQuest = quest });

        await QuestProgressTracker.AddMonsterKillAsync(killer, monster, (_, _, _, _) => ValueTask.CompletedTask).ConfigureAwait(false);

        Assert.That(killerStates[0].RequirementStates.Single().KillCount, Is.EqualTo(1));
        Assert.That(memberStates[0].RequirementStates.FirstOrDefault()?.KillCount ?? 0, Is.EqualTo(expected));
    }

    /// <summary>
    /// An event goal of the chain counts its level and every higher one.
    /// </summary>
    /// <param name="completedLevel">The level of the completed event.</param>
    /// <param name="expected">The counted completions.</param>
    /// <returns>The task.</returns>
    [TestCase((byte)2, 0)]
    [TestCase((byte)3, 1)]
    [TestCase((byte)7, 1)]
    public async Task ChainEventGoalsCountThisLevelOrHigherAsync(byte completedLevel, int expected)
    {
        var (player, questStates, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var quest = CreateQuest(npc, QuestScaling.StoryChainGroup, 1);
        quest.RequiredEvents.Add(new BasicModel.QuestEventRequirement { Id = Guid.NewGuid(), EventType = MiniGameType.BloodCastle, EventLevel = 3, MinimumNumber = 2 });
        var state = new BasicModel.CharacterQuestState { Group = quest.Group, ActiveQuest = quest };
        questStates.Add(state);

        await QuestProgressTracker.AddEventCompletionAsync([player], MiniGameType.BloodCastle, completedLevel).ConfigureAwait(false);

        Assert.That(state.EventStates.FirstOrDefault()?.Count ?? 0, Is.EqualTo(expected));
    }

    /// <summary>
    /// A character can carry as many of a quest item as the running quests ask for, also when the item is limited
    /// to fewer. Each item level counts on its own: a Scroll of Emperor and a Ring of Honor are one item definition.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task QuestItemsAreLimitedPerAskedLevelAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var definition = new BasicModel.ItemDefinition { Id = Guid.NewGuid(), StorageLimitPerCharacter = 1, Width = 1, Height = 1 };
        Item Create(byte level) => new BasicModel.Item { Id = Guid.NewGuid(), Definition = definition, Level = level };

        var scroll = CreateQuest(npc, QuestScaling.StoryChainGroup, 1);
        AddItemGoal(scroll, definition, 0, 3);
        questStates.Add(new BasicModel.CharacterQuestState { Group = scroll.Group, ActiveQuest = scroll });
        var slot = InventoryConstants.EquippableSlotsCount;
        for (var i = 0; i < 3; i++)
        {
            Assert.That(player.CanCarryAnother(Create(0)), Is.True, $"scroll {i + 1}");
            await player.Inventory!.AddItemAsync(slot++, Create(0)).ConfigureAwait(false);
        }

        Assert.That(player.CanCarryAnother(Create(0)), Is.False, "the quest asks for three");

        // A second quest asks for the other level of the same definition. The three scrolls don't block it.
        var ring = CreateQuest(npc, 0, 2);
        ring.QuestGiver = null;
        AddItemGoal(ring, definition, 1, 1);
        questStates.Add(new BasicModel.CharacterQuestState { Group = 0, ActiveQuest = ring });

        Assert.That(player.CanCarryAnother(Create(1)), Is.True);
        await player.Inventory!.AddItemAsync(slot, Create(1)).ConfigureAwait(false);
        Assert.That(player.CanCarryAnother(Create(1)), Is.False);
    }

    /// <summary>
    /// A quest of the old sets which the character still runs is gone for good: it can't be handed in, shows no
    /// marker and counts nothing.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task AnOldRunningQuestIsDeadAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtMasterAsync().ConfigureAwait(false);
        var monster = new BasicModel.MonsterDefinition { Id = Guid.NewGuid() };
        var old = CreateQuest(npc, 100, 1);
        old.RequiredMonsterKills.Add(new BasicModel.QuestMonsterKillRequirement { Id = Guid.NewGuid(), Monster = monster, MinimumNumber = 0 });
        var state = new BasicModel.CharacterQuestState { Group = 100, ActiveQuest = old };
        questStates.Add(state);

        Assert.That(player.GetCompletableQuestsOfOpenedNpc(), Is.Empty);
        await QuestProgressTracker.AddMonsterKillAsync(player, monster, (_, _, _, _) => ValueTask.CompletedTask).ConfigureAwait(false);
        Assert.That(state.RequirementStates, Is.Empty);
        await new QuestCompletionAction().CompleteQuestAsync(player, 100, old.Number).ConfigureAwait(false);
        Assert.That(state.LastFinishedQuest, Is.Null);
    }

    private static void AddItemGoal(BasicModel.QuestDefinition quest, BasicModel.ItemDefinition item, byte level, int amount)
    {
        quest.RequiredItems.Add(new BasicModel.QuestItemRequirement
        {
            Id = Guid.NewGuid(),
            Item = item,
            DropItemGroup = new BasicModel.DropItemGroup { Id = Guid.NewGuid(), ItemLevel = level },
            MinimumNumber = amount,
        });
    }

    private static BasicModel.QuestDefinition CreateQuest(BasicModel.MonsterDefinition npc, short group, int position)
    {
        var quest = new BasicModel.QuestDefinition
        {
            Id = Guid.NewGuid(),
            Group = group,
            Number = (short)((3 * position) - 2),
            StartingNumber = (short)((3 * position) - 3),
            RequiresPreviousQuest = position > 1,
            QuestGiver = npc,
        };
        npc.Quests.Add(quest);
        return quest;
    }

    private static async Task<(Player Player, List<CharacterQuestState> QuestStates, BasicModel.MonsterDefinition Npc)> CreatePlayerAtMasterAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var questStates = new List<CharacterQuestState>();
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(questStates);
        var npc = new BasicModel.MonsterDefinition { Number = PlayerQuestExtensions.QuestMasterNpcNumber };
        player.OpenedNpc = new NonPlayerCharacter(null!, npc, null!);
        return (player, questStates, npc);
    }
}
