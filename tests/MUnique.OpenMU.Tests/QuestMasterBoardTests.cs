// <copyright file="QuestMasterBoardTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameLogic.Views.Quest;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests what the quest master tells the client for its quest board.
/// </summary>
[TestFixture]
public class QuestMasterBoardTests
{
    private const short QuestMaster = 385;

    /// <summary>
    /// The board is the only place to hand a quest in, so a running quest stays listed when its requirements aren't met anymore.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RunningQuestStaysListedWithoutItsRequirementsAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtNpcAsync(QuestMaster).ConfigureAwait(false);
        var running = CreateQuest(0);
        running.MinimumCharacterLevel = 400;
        npc.Quests.Add(running);
        questStates.Add(new BasicModel.CharacterQuestState { Group = 100, ActiveQuest = running });

        var list = player.GetQuestListOfOpenedNpc();

        Assert.That(list, Is.EqualTo(new[] { running }));
    }

    /// <summary>
    /// The number in the list tells the board whether the quest is open, running or ready to be handed in.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ListNumberTellsTheStateOfTheQuestAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtNpcAsync(QuestMaster).ConfigureAwait(false);
        var quest = CreateQuest(3);
        var kills = new BasicModel.QuestMonsterKillRequirement { Id = Guid.NewGuid(), MinimumNumber = 2 };
        quest.RequiredMonsterKills.Add(kills);
        npc.Quests.Add(quest);

        Assert.That(player.GetQuestListNumber(quest), Is.EqualTo(3));

        var state = new BasicModel.CharacterQuestState { Group = 100, ActiveQuest = quest };
        questStates.Add(state);
        Assert.That(player.GetQuestListNumber(quest), Is.EqualTo(4));

        state.RequirementStates.Add(new BasicModel.QuestMonsterKillRequirementState { Requirement = kills, KillCount = 2 });
        Assert.That(player.GetQuestListNumber(quest), Is.EqualTo(5));
    }

    /// <summary>
    /// Other npcs keep the number which the client needs to select the quest.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task OtherNpcsListTheStartingNumberAsync()
    {
        var (player, questStates, npc) = await CreatePlayerAtNpcAsync(257).ConfigureAwait(false);
        var quest = CreateQuest(3);
        npc.Quests.Add(quest);
        questStates.Add(new BasicModel.CharacterQuestState { Group = 100, ActiveQuest = quest });

        Assert.That(player.GetQuestListNumber(quest), Is.EqualTo(3));
    }

    /// <summary>
    /// Before the quest is accepted, the board already gets its objective and rewards.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SelectingAQuestAtTheMasterShowsAPreviewAsync()
    {
        var (player, _, npc) = await CreatePlayerAtNpcAsync(QuestMaster).ConfigureAwait(false);
        var quest = CreateQuest(0);
        npc.Quests.Add(quest);

        await new QuestSelectAction().SelectQuestAsync(player, 100, 0).ConfigureAwait(false);

        Mock.Get(player.ViewPlugIns.GetPlugIn<IQuestProgressPlugIn>()!).Verify(v => v.ShowQuestPreviewAsync(quest), Times.Once);
    }

    private static BasicModel.QuestDefinition CreateQuest(short startingNumber) =>
        new() { Id = Guid.NewGuid(), Group = 100, StartingNumber = startingNumber, Number = (short)(startingNumber + 1) };

    private static async Task<(Player Player, List<CharacterQuestState> QuestStates, BasicModel.MonsterDefinition Npc)> CreatePlayerAtNpcAsync(short npcNumber)
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var questStates = new List<CharacterQuestState>();
        Mock.Get(player.SelectedCharacter!).Setup(c => c.QuestStates).Returns(questStates);
        var npc = new BasicModel.MonsterDefinition { Number = npcNumber };
        player.OpenedNpc = new NonPlayerCharacter(null!, npc, null!);
        return (player, questStates, npc);
    }
}
