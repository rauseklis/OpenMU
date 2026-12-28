// <copyright file="QuestDoubleHandInTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Collections;
using System.Reflection;
using System.Threading;
using Moq;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.Persistence;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests that a quest can't be handed in twice.
/// </summary>
[TestFixture]
public class QuestDoubleHandInTests
{
    private const short Group = QuestScaling.StoryChainGroup;

    /// <summary>
    /// When a reward fails, the quest is closed anyway, so that the other rewards aren't paid again.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FailingRewardDoesNotLeaveTheQuestOpenAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.Configuration.MaximumInventoryMoney = 5000;
        var context = player.PersistenceContext;
        var quest = context.CreateNew<QuestDefinition>();
        quest.Group = Group;
        quest.Number = 1;
        var money = context.CreateNew<QuestReward>();
        money.RewardType = QuestRewardType.Money;
        money.Value = 1000;
        quest.Rewards.Add(money);
        var broken = context.CreateNew<QuestReward>();
        broken.RewardType = QuestRewardType.Item; // no item assigned, so paying it throws
        quest.Rewards.Add(broken);
        var state = context.CreateNew<CharacterQuestState>();
        state.Group = Group;
        state.ActiveQuest = quest;
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(new List<CharacterQuestState> { state });
        var action = new QuestCompletionAction();

        Assert.That(async () => await action.CompleteQuestAsync(player, Group, 1).ConfigureAwait(false), Throws.InvalidOperationException);
        await action.CompleteQuestAsync(player, Group, 1).ConfigureAwait(false);

        Assert.That(state.ActiveQuest, Is.Null);
        Assert.That(player.Money, Is.EqualTo(1000));
    }

    /// <summary>
    /// Two players who create the first object of a type at the same moment don't disturb each other.
    /// </summary>
    [Test]
    public void CreatingTheFirstObjectOfATypeAtTheSameTimeDoesNotFail()
    {
        var cache = (IDictionary)typeof(TypeHelper).GetField("BaseToPersistentTypes", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        var origin = typeof(BasicModel.AccountQuestClaim).Assembly;
        var failures = 0;
        const int Threads = 8;
        for (var round = 0; round < 200; round++)
        {
            cache.Remove(typeof(AccountQuestClaim));
            using var barrier = new Barrier(Threads);
            var threads = Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
            {
                barrier.SignalAndWait();
                try
                {
                    origin.CreateNew<AccountQuestClaim>();
                }
                catch (ArgumentException)
                {
                    Interlocked.Increment(ref failures);
                }
            })).ToList();
            threads.ForEach(t => t.Start());
            threads.ForEach(t => t.Join());
        }

        Assert.That(failures, Is.Zero);
    }
}
