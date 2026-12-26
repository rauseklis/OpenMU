// <copyright file="HonorPointsTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Tests the Honour Points which quests pay.
/// </summary>
[TestFixture]
public class HonorPointsTests
{
    private const short Group = QuestScaling.StoryChainGroup;
    private const short Number = 1;

    /// <summary>
    /// The quest window gets the points as a reward of their own.
    /// </summary>
    [Test]
    public void HonourRewardIsSentToTheClient()
    {
        var sent = MUnique.OpenMU.GameServer.RemoteView.Quest.EnumExtensions.Convert(QuestRewardType.HonorPoints);

        Assert.That((int)sent, Is.EqualTo(200));
    }

    /// <summary>
    /// The chain's stat points stop at the same cap as those of the older quests.
    /// </summary>
    /// <param name="earned">The stat points which the character got from quests before.</param>
    /// <param name="expected">The value of the reward.</param>
    [TestCase(0, 2)]
    [TestCase(4999, 1)]
    [TestCase(5000, 0)]
    public async ValueTask StoryStatPointsStopAtTheCapAsync(int earned, int expected)
    {
        var (player, state) = await CreateScenarioAsync(0).ConfigureAwait(false);
        player.SelectedCharacter!.QuestStatPoints = earned;
        var reward = player.PersistenceContext.CreateNew<QuestReward>();
        reward.RewardType = QuestRewardType.LevelUpPoints;
        reward.Value = 2;

        Assert.That(player.GetRewardValue(state.ActiveQuest!, reward), Is.EqualTo(expected));
    }

    /// <summary>
    /// The points are paid with the hand-in, and a second hand-in pays nothing.
    /// </summary>
    [Test]
    public async ValueTask CompletingAQuestPaysHonorPointsOnceAsync()
    {
        var (player, _) = await CreateScenarioAsync(0).ConfigureAwait(false);
        var action = new QuestCompletionAction();

        await action.CompleteQuestAsync(player, Group, Number).ConfigureAwait(false);
        await action.CompleteQuestAsync(player, Group, Number).ConfigureAwait(false);

        Assert.That(player.SelectedCharacter!.HonorPoints, Is.EqualTo(5));
        Mock.Get(player.ViewPlugIns.GetPlugIn<IShowMessagePlugIn>()!).Verify(
            v => v.ShowMessageAsync("Honour Points: +5 (total 5)", MessageType.BlueNormal),
            Times.Once);
    }

    /// <summary>
    /// A quest which stays open, because the zen doesn't fit, pays no points.
    /// </summary>
    [Test]
    public async ValueTask NoHonorPointsWhenTheZenDoesNotFitAsync()
    {
        var (player, questState) = await CreateScenarioAsync(4500).ConfigureAwait(false);

        await new QuestCompletionAction().CompleteQuestAsync(player, Group, Number).ConfigureAwait(false);

        Assert.That(questState.ActiveQuest, Is.Not.Null);
        Assert.That(player.SelectedCharacter!.HonorPoints, Is.Zero);
    }

    private static async ValueTask<(Player Player, CharacterQuestState State)> CreateScenarioAsync(int startMoney)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.Configuration.MaximumInventoryMoney = 5000;
        player.Money = startMoney;

        var context = player.PersistenceContext;
        var quest = context.CreateNew<QuestDefinition>();
        quest.Group = Group;
        quest.Number = Number;
        var money = context.CreateNew<QuestReward>();
        money.RewardType = QuestRewardType.Money;
        money.Value = 1000;
        quest.Rewards.Add(money);
        var honor = context.CreateNew<QuestReward>();
        honor.RewardType = QuestRewardType.HonorPoints;
        honor.Value = 5;
        quest.Rewards.Add(honor);

        var questState = context.CreateNew<CharacterQuestState>();
        questState.Group = Group;
        questState.ActiveQuest = quest;
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(new List<CharacterQuestState> { questState });
        return (player, questState);
    }
}
