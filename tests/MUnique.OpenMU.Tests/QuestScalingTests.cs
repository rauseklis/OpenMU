// <copyright file="QuestScalingTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests how kill counts and stat points follow the resets of the player.
/// </summary>
[TestFixture]
public class QuestScalingTests
{
    /// <summary>
    /// The first quest of a set asks for 50 kills, the last one for 5000 plus 900 per reset.
    /// </summary>
    /// <param name="resets">The resets.</param>
    /// <param name="count">The number of quests of the set.</param>
    /// <param name="last">The expected kills of the last quest.</param>
    /// <returns>The task.</returns>
    [TestCase(0, 59, 5000)]
    [TestCase(20, 139, 23000)]
    [TestCase(50, 139, 50000)]
    [TestCase(60, 139, 50000)]
    public async Task KillsRiseFromFiftyToTheLastQuestAsync(int resets, int count, int last)
    {
        var (player, quests) = await CreateSetAsync(resets, count).ConfigureAwait(false);

        var kills = quests.Select(q => player.GetRequiredKills(q, q.RequiredMonsterKills.First())).ToList();

        Assert.That(kills[0], Is.EqualTo(50));
        Assert.That(kills[^1], Is.EqualTo(last));
        Assert.That(kills, Is.Ordered);
        Assert.That(kills.Select(k => k % 5), Has.All.EqualTo(0));
    }

    /// <summary>
    /// The sets of all resets pay exactly 5000 stat points together, each set its share, spread evenly.
    /// </summary>
    /// <param name="count">The number of quests of the set.</param>
    /// <returns>The task.</returns>
    [TestCase(59)]
    [TestCase(139)]
    public async Task StatPointsOfAllSetsAreExactlyFiveThousandAsync(int count)
    {
        var total = 0;
        for (var resets = 0; resets <= 50; resets++)
        {
            var (player, quests) = await CreateSetAsync(resets, count).ConfigureAwait(false);
            var points = quests.Select(q => player.GetRewardValue(q, q.Rewards.First())).ToList();

            Assert.That(points.Sum(), Is.InRange(98, 99), $"reset {resets}");
            Assert.That(points.Max() - points.Min(), Is.LessThanOrEqualTo(1));
            total += points.Sum();
        }

        Assert.That(total, Is.EqualTo(5000));
    }

    /// <summary>
    /// A character never gets more than 5000 quest stat points, also when it does a set again beyond the last reset.
    /// </summary>
    /// <param name="earned">The points which the character already has from quests.</param>
    /// <param name="expected">The points which the quest still pays.</param>
    /// <returns>The task.</returns>
    [TestCase(0, 99)]
    [TestCase(4990, 10)]
    [TestCase(5000, 0)]
    [TestCase(6000, 0)]
    public async Task QuestStatPointsStopAtFiveThousandAsync(int earned, int expected)
    {
        var (player, quests) = await CreateSetAsync(60, 1).ConfigureAwait(false);
        player.SelectedCharacter!.QuestStatPoints = earned;

        Assert.That(player.GetRewardValue(quests[0], quests[0].Rewards.First()), Is.EqualTo(expected));
    }

    /// <summary>
    /// Quests which aren't open at the resets of the player don't take up a place in the set.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ClosedQuestsDontCountAsync()
    {
        var (player, quests) = await CreateSetAsync(1, 3).ConfigureAwait(false);
        quests[1].MaximumResets = 0;
        quests[1].LimitedToResets = true;

        Assert.That(player.GetRequiredKills(quests[0], quests[0].RequiredMonsterKills.First()), Is.EqualTo(50));
        Assert.That(player.GetRequiredKills(quests[2], quests[2].RequiredMonsterKills.First()), Is.EqualTo(5900));
    }

    /// <summary>
    /// Beyond the fiftieth reset the set of the fiftieth stays open.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task TheLastSetStaysOpenAsync()
    {
        var (player, quests) = await CreateSetAsync(60, 1).ConfigureAwait(false);
        quests[0].MaximumResets = 50;
        quests[0].LimitedToResets = true;

        Assert.That(quests[0].IsOpenAtReset(player.GetResets()), Is.True);
    }

    /// <summary>
    /// The bonus quest and the quests of other npcs keep their stored numbers.
    /// </summary>
    /// <param name="group">The group.</param>
    /// <returns>The task.</returns>
    [TestCase(101)]
    [TestCase(0)]
    public async Task OtherGroupsKeepTheirStoredNumbersAsync(short group)
    {
        var (player, quests) = await CreateSetAsync(0, 1).ConfigureAwait(false);
        quests[0].Group = group;

        Assert.That(player.GetRequiredKills(quests[0], quests[0].RequiredMonsterKills.First()), Is.EqualTo(1));
        Assert.That(player.GetRewardValue(quests[0], quests[0].Rewards.First()), Is.EqualTo(7));
    }

    /// <summary>
    /// A quest of the chain can only be handed in with the scaled number of kills.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task CompletionNeedsTheScaledKillsAsync()
    {
        var (player, quests) = await CreateSetAsync(0, 2).ConfigureAwait(false);
        var requirement = quests[0].RequiredMonsterKills.First();
        var progress = new BasicModel.QuestMonsterKillRequirementState { Requirement = requirement, KillCount = 49 };
        var state = new BasicModel.CharacterQuestState { Group = 100, ActiveQuest = quests[0] };
        state.RequirementStates.Add(progress);
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns([state]);

        Assert.That(player.IsReadyToComplete(quests[0]), Is.False);
        await new QuestCompletionAction().CompleteQuestAsync(player, 100, quests[0].Number).ConfigureAwait(false);
        Assert.That(state.LastFinishedQuest, Is.Null);

        progress.KillCount = 50;
        Assert.That(player.IsReadyToComplete(quests[0]), Is.True);
    }

    private static async Task<(Player Player, List<BasicModel.QuestDefinition> Quests)> CreateSetAsync(int resets, int count)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var npc = new BasicModel.MonsterDefinition { Number = 385 };
        player.OpenedNpc = new NonPlayerCharacter(null!, npc, null!);
        player.Attributes![Stats.Resets] = resets;
        var quests = new List<BasicModel.QuestDefinition>();
        for (var i = 0; i < count; i++)
        {
            var quest = new BasicModel.QuestDefinition { Id = Guid.NewGuid(), Group = 100, Number = (short)((3 * i) + 1), StartingNumber = (short)(3 * i), QuestGiver = npc };
            quest.RequiredMonsterKills.Add(new BasicModel.QuestMonsterKillRequirement { Id = Guid.NewGuid(), MinimumNumber = 1 });
            quest.Rewards.Add(new BasicModel.QuestReward { Id = Guid.NewGuid(), RewardType = QuestRewardType.LevelUpPoints, Value = 7 });
            npc.Quests.Add(quest);
            quests.Add(quest);
        }

        return (player, quests);
    }
}
