// <copyright file="StoryGatherTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Views.Quest;

/// <summary>
/// Tests the quest items of the gathering quests, which lie in one stack.
/// </summary>
[TestFixture]
public class StoryGatherTests
{
    private const short Group = QuestScaling.StoryChainGroup;
    private const short Number = 1;

    /// <summary>
    /// A stack counts with all its pieces.
    /// </summary>
    /// <param name="carried">The pieces in the stack.</param>
    /// <param name="ready">Whether the quest can be handed in.</param>
    [TestCase(2, false)]
    [TestCase(3, true)]
    public async ValueTask AStackCountsItsPiecesAsync(int carried, bool ready)
    {
        var (player, quest, _) = await CreateScenarioAsync(carried).ConfigureAwait(false);

        Assert.That(player.IsReadyToComplete(quest), Is.EqualTo(ready));
    }

    /// <summary>
    /// The hand-in takes the asked pieces and leaves the rest.
    /// </summary>
    /// <param name="carried">The pieces in the stack.</param>
    /// <param name="left">The pieces which stay.</param>
    [TestCase(3, 0)]
    [TestCase(5, 2)]
    public async ValueTask TheHandInTakesTheAskedPiecesAsync(int carried, int left)
    {
        var (player, _, _) = await CreateScenarioAsync(carried).ConfigureAwait(false);

        await new QuestCompletionAction().CompleteQuestAsync(player, Group, Number).ConfigureAwait(false);

        Assert.That(player.Inventory!.Items.Sum(i => (int)i.Durability), Is.EqualTo(left));
    }

    /// <summary>
    /// No more pieces can be picked up than the quest asks for.
    /// </summary>
    /// <param name="carried">The pieces in the stack.</param>
    /// <param name="another">Whether one more can be picked up.</param>
    [TestCase(2, true)]
    [TestCase(3, false)]
    public async ValueTask NoMorePiecesThanAskedAsync(int carried, bool another)
    {
        var (player, _, item) = await CreateScenarioAsync(carried).ConfigureAwait(false);

        Assert.That(player.CanCarryAnother(item), Is.EqualTo(another));
    }

    /// <summary>
    /// The game learns how many pieces the running quest asks for, to show them on the item.
    /// </summary>
    [Test]
    public async ValueTask TheClientLearnsTheAskedAmountAsync()
    {
        var (player, _, _) = await CreateScenarioAsync(1).ConfigureAwait(false);

        await player.UpdateQuestMarkersAsync(force: true).ConfigureAwait(false);

        Mock.Get(player.ViewPlugIns.GetPlugIn<IQuestItemGoalPlugIn>()!).Verify(
            v => v.ShowQuestItemGoalsAsync(It.Is<IReadOnlyList<QuestItemGoal>>(goals => goals.Count == 1 && goals[0] == new QuestItemGoal(14, 200, 3))),
            Times.Once);
    }

    /// <summary>
    /// The list keeps room for the next event quest behind a long chain.
    /// </summary>
    [Test]
    public async ValueTask TheListHoldsTheChainAndTheEventsAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var context = player.PersistenceContext;
        var roland = context.CreateNew<MonsterDefinition>();
        roland.Number = PlayerQuestExtensions.QuestMasterNpcNumber;
        QuestDefinition Add(short group, short number)
        {
            var quest = context.CreateNew<QuestDefinition>();
            quest.Group = group;
            quest.Number = number;
            quest.QuestGiver = roland;
            roland.Quests.Add(quest);
            return quest;
        }

        for (short i = 1; i <= 30; i++)
        {
            Add(Group, i);
            Add(QuestScaling.StoryEventGroup, i);
        }

        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(new List<CharacterQuestState>());
        player.OpenedNpc = new NonPlayerCharacter(new MonsterSpawnArea(), roland, player.CurrentMap!);

        var list = player.GetQuestListOfOpenedNpc();

        Assert.That(list, Has.Count.EqualTo(20));
        Assert.That(list.Count(q => q.Group == Group), Is.EqualTo(14));
        Assert.That(list[0].Number, Is.EqualTo(1));
        Assert.That(list[14].Group, Is.EqualTo(QuestScaling.StoryEventGroup));
        Assert.That(list[14].Number, Is.EqualTo(1));
    }

    /// <summary>
    /// The quest window counts the pieces of a stack, not the stack.
    /// </summary>
    [Test]
    public async ValueTask TheQuestWindowCountsPiecesAsync()
    {
        var (player, quest, _) = await CreateScenarioAsync(3).ConfigureAwait(false);

        Assert.That(player.CountPieces(quest.RequiredItems.First().Item), Is.EqualTo(3));
    }

    private static async ValueTask<(Player Player, QuestDefinition Quest, Item Item)> CreateScenarioAsync(int carried)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var context = player.PersistenceContext;

        var definition = context.CreateNew<ItemDefinition>();
        definition.Group = 14;
        definition.Number = 200;
        definition.Width = 1;
        definition.Height = 1;
        definition.Durability = 50;
        definition.StorageLimitPerCharacter = 1;

        var quest = context.CreateNew<QuestDefinition>();
        quest.Group = Group;
        quest.Number = Number;
        var required = context.CreateNew<QuestItemRequirement>();
        required.Item = definition;
        required.MinimumNumber = 3;
        quest.RequiredItems.Add(required);

        var state = context.CreateNew<CharacterQuestState>();
        state.Group = Group;
        state.ActiveQuest = quest;
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(new List<CharacterQuestState> { state });

        var item = context.CreateNew<Item>();
        item.Definition = definition;
        item.Durability = carried;
        await player.Inventory!.AddItemAsync(item).ConfigureAwait(false);
        return (player, quest, item);
    }
}
