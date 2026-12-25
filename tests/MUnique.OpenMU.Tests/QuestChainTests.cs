// <copyright file="QuestChainTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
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
