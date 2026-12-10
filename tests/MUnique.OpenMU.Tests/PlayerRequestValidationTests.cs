// <copyright file="PlayerRequestValidationTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Quests;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Quests;
using MUnique.OpenMU.GameServer.MessageHandler;
using MUnique.OpenMU.GameServer.MessageHandler.Vault;
using MUnique.OpenMU.Network.Packets.ClientToServer;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests that requests which the game client would never send are refused.
/// </summary>
[TestFixture]
public class PlayerRequestValidationTests
{
    private static readonly Point Start = new(100, 100);

    /// <summary>
    /// A skill moves the character a few tiles.
    /// </summary>
    [Test]
    public async ValueTask AShortInstantMoveIsDoneAsync()
    {
        var player = await CreatePlayerAtStartAsync();

        await SendInstantMoveAsync(player, new Point(103, 102));

        Assert.That(player.Position, Is.EqualTo(new Point(103, 102)));
    }

    /// <summary>
    /// No skill moves the character across the map.
    /// </summary>
    [Test]
    public async ValueTask AnInstantMoveAcrossTheMapIsRefusedAsync()
    {
        var player = await CreatePlayerAtStartAsync();

        await SendInstantMoveAsync(player, new Point(200, 200));

        Assert.That(player.Position, Is.EqualTo(Start));
    }

    /// <summary>
    /// A dead character does not move.
    /// </summary>
    [Test]
    public async ValueTask ADeadCharacterCannotMoveInstantlyAsync()
    {
        var player = await CreatePlayerAtStartAsync();
        player.IsAlive = false;

        await SendInstantMoveAsync(player, new Point(103, 102));

        Assert.That(player.Position, Is.EqualTo(Start));
    }

    /// <summary>
    /// A dead character cannot use the warp menu, and pays nothing for trying.
    /// </summary>
    [Test]
    public async ValueTask ADeadCharacterCannotWarpAsync()
    {
        var player = await CreatePlayerAtStartAsync();
        player.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        player.Money = 10_000;
        player.IsAlive = false;
        var warpInfo = new WarpInfo
        {
            Costs = 2000,
            Gate = new ExitGate { Map = player.GameContext.Configuration.Maps.First(), X1 = 10, X2 = 10, Y1 = 10, Y2 = 10 },
        };

        await new WarpAction().WarpToAsync(player, warpInfo);

        Assert.That(player.Money, Is.EqualTo(10_000));
        Assert.That(player.Position, Is.EqualTo(Start));
    }

    /// <summary>
    /// Zen cannot be taken out of a vault which is still locked by its PIN.
    /// </summary>
    [Test]
    public async ValueTask ZenStaysInALockedVaultAsync()
    {
        var player = await CreatePlayerWithOpenVaultAsync(1_000_000);
        player.IsVaultLocked = true;

        await SendVaultWithdrawalAsync(player, 500_000);

        Assert.That(player.Money, Is.EqualTo(0));
        Assert.That(player.Vault!.ItemStorage.Money, Is.EqualTo(1_000_000));
    }

    /// <summary>
    /// Zen can be taken out of the vault which the player has open.
    /// </summary>
    [Test]
    public async ValueTask ZenCanBeTakenFromAnOpenVaultAsync()
    {
        var player = await CreatePlayerWithOpenVaultAsync(1_000_000);

        await SendVaultWithdrawalAsync(player, 500_000);

        Assert.That(player.Money, Is.EqualTo(500_000));
    }

    /// <summary>
    /// A quest which cannot be repeated stays done, also after a later quest of its group was finished.
    /// </summary>
    [Test]
    public void AnEarlierQuestCannotBeStartedAgain()
    {
        var earlier = new QuestDefinition { Group = 0, Number = 2 };
        var later = new QuestDefinition { Group = 0, Number = 3 };
        var next = new QuestDefinition { Group = 0, Number = 4 };
        var state = new CharacterQuestState { Group = 0, LastFinishedQuest = later };

        Assert.That(state.IsDoneForGood(earlier), Is.True);
        Assert.That(state.IsDoneForGood(later), Is.True);
        Assert.That(state.IsDoneForGood(next), Is.False);
    }

    /// <summary>
    /// Repeatable quests are not affected by the order.
    /// </summary>
    [Test]
    public void ARepeatableQuestCanBeStartedAgain()
    {
        var repeatable = new QuestDefinition { Group = 15, Number = 2, Repeatable = true };
        var state = new CharacterQuestState { Group = 15, LastFinishedQuest = new QuestDefinition { Group = 15, Number = 3, Repeatable = true } };

        Assert.That(state.IsDoneForGood(repeatable), Is.False);
    }

    private static async ValueTask<Player> CreatePlayerAtStartAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync();
        player.IsAlive = true;
        player.Position = Start;
        return player;
    }

    private static async ValueTask<Player> CreatePlayerWithOpenVaultAsync(int vaultMoney)
    {
        var player = await CreatePlayerAtStartAsync();
        player.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        player.GameContext.Configuration.MaximumVaultMoney = int.MaxValue;
        var itemStorage = new Mock<ItemStorage>();
        itemStorage.SetupAllProperties();
        itemStorage.Setup(i => i.Items).Returns(new List<Item>());
        itemStorage.Object.Money = vaultMoney;
        var account = Mock.Get(player.Account!);
        account.Setup(a => a.Vault).Returns(itemStorage.Object);
        account.Setup(a => a.ExtraVaults).Returns(new List<ItemStorage>());
        player.Vault = new Storage(InventoryConstants.WarehouseSize, itemStorage.Object);
        player.OpenedNpc = new NonPlayerCharacter(null!, new MonsterDefinition { NpcWindow = NpcWindow.VaultStorage }, null!);
        Assert.That(await player.PlayerState.TryAdvanceToAsync(PlayerState.NpcDialogOpened), Is.True);
        return player;
    }

    private static async ValueTask SendInstantMoveAsync(Player player, Point target)
    {
        var packet = new byte[InstantMoveRequest.Length];
        InstantMoveRequestRef request = packet;
        request.TargetX = target.X;
        request.TargetY = target.Y;
        await new CharacterMoveHandlerPlugIn().HandlePacketAsync(player, packet);
    }

    private static async ValueTask SendVaultWithdrawalAsync(Player player, uint amount)
    {
        var packet = new byte[VaultMoveMoneyRequest.Length];
        VaultMoveMoneyRequestRef request = packet;
        request.Direction = VaultMoveMoneyRequest.VaultMoneyMoveDirection.VaultToInventory;
        request.Amount = amount;
        await new VaultMoneyHandlerPlugIn().HandlePacketAsync(player, packet);
    }
}
