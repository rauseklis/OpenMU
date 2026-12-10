// <copyright file="QuestOrderTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the order in which the quests of a chain can be started.
/// </summary>
[TestFixture]
public class QuestOrderTests
{
    /// <summary>
    /// A later step of the chain can only be started after the one before has been finished.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StepsCannotBeSkippedAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var questStates = new List<CharacterQuestState>();
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(questStates);
        var npc = new BasicModel.MonsterDefinition();
        var first = new BasicModel.QuestDefinition { Id = Guid.NewGuid(), Group = 0, Number = 4 };
        var second = new BasicModel.QuestDefinition { Id = Guid.NewGuid(), Group = 0, Number = 5 };
        var third = new BasicModel.QuestDefinition { Id = Guid.NewGuid(), Group = 0, Number = 6 };
        npc.Quests.Add(first);
        npc.Quests.Add(second);
        npc.Quests.Add(third);
        player.OpenedNpc = new NonPlayerCharacter(null!, npc, null!);
        var action = new QuestStartAction();

        await action.StartQuestAsync(player, 0, 6).ConfigureAwait(false);
        Assert.That(ActiveQuest(player), Is.Null, "The third step was started without the others.");

        await action.StartQuestAsync(player, 0, 4).ConfigureAwait(false);
        Assert.That(ActiveQuest(player), Is.SameAs(first));

        var state = player.SelectedCharacter!.QuestStates.Single();
        state.ActiveQuest = null;
        state.LastFinishedQuest = first;

        await action.StartQuestAsync(player, 0, 6).ConfigureAwait(false);
        Assert.That(ActiveQuest(player), Is.Null, "The second step was skipped.");

        await action.StartQuestAsync(player, 0, 5).ConfigureAwait(false);
        Assert.That(ActiveQuest(player), Is.SameAs(second));
    }

    private static QuestDefinition? ActiveQuest(Player player) => player.SelectedCharacter!.QuestStates.FirstOrDefault()?.ActiveQuest;
}
