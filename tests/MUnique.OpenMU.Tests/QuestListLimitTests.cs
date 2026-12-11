// <copyright file="QuestListLimitTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests the quest list which a quest NPC offers. The game client has room for 20 entries.
/// </summary>
[TestFixture]
public class QuestListLimitTests
{
    /// <summary>
    /// The list never gets longer than what the client can hold.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ListIsCutToTheClientLimitAsync()
    {
        var (player, _, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        for (short i = 1; i <= 30; i++)
        {
            npc.Quests.Add(CreateQuest(i));
        }

        var list = player.GetQuestListOfOpenedNpc();

        Assert.That(list.Select(q => q.Group), Is.EqualTo(Enumerable.Range(1, 20).Select(i => (short)i)));
    }

    /// <summary>
    /// A running quest stays in the list, even when it would be cut off otherwise; it couldn't be handed in without it.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RunningQuestIsNeverCutOffAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        for (short i = 1; i <= 30; i++)
        {
            npc.Quests.Add(CreateQuest(i));
        }

        var running = npc.Quests.Single(q => q.Group == 30);
        questStates.Add(new BasicModel.CharacterQuestState { Group = 30, ActiveQuest = running });

        var list = player.GetQuestListOfOpenedNpc();

        Assert.That(list, Has.Count.EqualTo(20));
        Assert.That(list[0], Is.SameAs(running));
    }

    /// <summary>
    /// A finished quest which can't be repeated doesn't take up a place in the list.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FinishedQuestIsNotListedAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtNpcAsync().ConfigureAwait(false);
        var finished = CreateQuest(1);
        var open = CreateQuest(2);
        npc.Quests.Add(finished);
        npc.Quests.Add(open);
        questStates.Add(new BasicModel.CharacterQuestState { Group = 1, LastFinishedQuest = finished });

        var list = player.GetQuestListOfOpenedNpc();

        Assert.That(list, Is.EqualTo(new[] { open }));
    }

    private static BasicModel.QuestDefinition CreateQuest(short group) => new() { Id = Guid.NewGuid(), Group = group, Number = 1 };

    private static async Task<(Player Player, List<CharacterQuestState> QuestStates, BasicModel.MonsterDefinition Npc)> CreatePlayerAtNpcAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var questStates = new List<CharacterQuestState>();
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(questStates);
        var npc = new BasicModel.MonsterDefinition();
        player.OpenedNpc = new NonPlayerCharacter(null!, npc, null!);
        return (player, questStates, npc);
    }
}
