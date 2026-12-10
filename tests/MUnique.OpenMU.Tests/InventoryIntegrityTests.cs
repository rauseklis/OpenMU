// <copyright file="InventoryIntegrityTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.ItemCrafting;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.PlayerActions;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.Trade;
using MUnique.OpenMU.GameLogic.Views.Trade;
using MUnique.OpenMU.Pathfinding;

/// <summary>
/// Tests that an item which left the inventory never comes back, and that a trade only
/// completes with the offer which both sides have seen.
/// </summary>
[TestFixture]
public class InventoryIntegrityTests
{
    private const byte FirstSlot = 20;
    private const byte SecondSlot = 21;

    /// <summary>
    /// An item which was dropped after visiting a crafting NPC stays dropped when the player leaves the game.
    /// </summary>
    [Test]
    public async ValueTask LeavingTheGameAfterACraftingNpcDoesNotBringBackDroppedItemsAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var item = CreateItem();
        var inventory = player.Inventory!;
        await inventory.AddItemAsync(FirstSlot, item).ConfigureAwait(false);

        await new TalkNpcAction().TalkToNpcAsync(player, CreateCraftingNpc()).ConfigureAwait(false);
        await new CloseNpcDialogAction().CloseNpcDialogAsync(player).ConfigureAwait(false);
        await new DropItemAction().DropItemAsync(player, FirstSlot, new Point(10, 10)).ConfigureAwait(false);
        Assert.That(inventory.Items, Does.Not.Contain(item), "precondition: the item was dropped");

        await player.RemoveFromGameAsync().ConfigureAwait(false);

        Assert.That(inventory.Items, Does.Not.Contain(item));
    }

    /// <summary>
    /// Zen which was spent after visiting a crafting NPC stays spent when the player leaves the game.
    /// </summary>
    [Test]
    public async ValueTask LeavingTheGameAfterACraftingNpcDoesNotBringBackSpentZenAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var wallet = player.SelectedCharacter!.Inventory!;
        player.Money = 1000;

        await new TalkNpcAction().TalkToNpcAsync(player, CreateCraftingNpc()).ConfigureAwait(false);
        await new CloseNpcDialogAction().CloseNpcDialogAsync(player).ConfigureAwait(false);
        Assert.That(player.TryRemoveMoney(900), Is.True);

        await player.RemoveFromGameAsync().ConfigureAwait(false);

        Assert.That(wallet.Money, Is.EqualTo(100));
    }

    /// <summary>
    /// Items which are still in the crafting window return to the inventory when the player leaves the game.
    /// </summary>
    [Test]
    public async ValueTask LeavingTheGameReturnsItemsFromTheCraftingWindowAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var item = CreateItem();
        var inventory = player.Inventory!;
        await inventory.AddItemAsync(FirstSlot, item).ConfigureAwait(false);

        await new TalkNpcAction().TalkToNpcAsync(player, CreateCraftingNpc()).ConfigureAwait(false);
        await new MoveItemAction().MoveItemAsync(player, FirstSlot, Storages.Inventory, 0, Storages.ChaosMachine).ConfigureAwait(false);
        Assert.That(inventory.Items, Does.Not.Contain(item), "precondition: the item is in the crafting window");

        await player.RemoveFromGameAsync().ConfigureAwait(false);

        Assert.That(inventory.Items, Does.Contain(item));
    }

    /// <summary>
    /// Cancelling a trade returns the offered items, but nothing which left the inventory in another way.
    /// </summary>
    [Test]
    public async ValueTask CancellingATradeOnlyReturnsTheOfferedItemsAsync()
    {
        var (trader, partner) = await OpenTradeAsync().ConfigureAwait(false);
        var offered = CreateItem();
        var dropped = CreateItem();
        await trader.Inventory!.AddItemAsync(FirstSlot, offered).ConfigureAwait(false);
        await trader.Inventory.AddItemAsync(SecondSlot, dropped).ConfigureAwait(false);

        // The item is dropped while the trade is open, after the trade has taken its snapshot.
        trader.BackupInventory = new BackupItemStorage(trader.Inventory.ItemStorage);
        trader.Money = 500;
        await new MoveItemAction().MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        await new DropItemAction().DropItemAsync(trader, SecondSlot, new Point(10, 10)).ConfigureAwait(false);
        Assert.That(trader.Inventory.Items, Does.Not.Contain(dropped), "precondition: the item was dropped");

        await new TradeCancelAction().CancelTradeAsync(trader).ConfigureAwait(false);

        Assert.That(trader.Inventory.Items, Does.Not.Contain(dropped));
        Assert.That(trader.Inventory.GetItem(FirstSlot), Is.SameAs(offered));
        Assert.That(trader.Money, Is.EqualTo(500));
        Assert.That(partner.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));
    }

    /// <summary>
    /// Taking an item out of the trade takes back the confirmation of the partner.
    /// </summary>
    [Test]
    public async ValueTask RemovingAnOfferedItemResetsTheConfirmationOfThePartnerAsync()
    {
        var (trader, partner) = await OpenTradeAsync().ConfigureAwait(false);
        var item = CreateItem();
        await trader.Inventory!.AddItemAsync(FirstSlot, item).ConfigureAwait(false);
        var move = new MoveItemAction();
        var button = new TradeButtonAction();
        await move.MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        await button.TradeButtonChangedAsync(partner, TradeButtonState.Checked).ConfigureAwait(false);

        await move.MoveItemAsync(trader, 0, Storages.Trade, FirstSlot, Storages.Inventory).ConfigureAwait(false);
        await button.TradeButtonChangedAsync(trader, TradeButtonState.Checked).ConfigureAwait(false);

        Assert.That(partner.PlayerState.CurrentState, Is.EqualTo(PlayerState.TradeOpened));
        Assert.That(trader.PlayerState.CurrentState, Is.EqualTo(PlayerState.TradeButtonPressed), "the trade is still open");
    }

    /// <summary>
    /// A confirmation which arrives immediately after the partner took something out of the offer is not
    /// accepted, because it was sent before the change could be seen.
    /// </summary>
    [Test]
    public async ValueTask ConfirmationRightAfterAReducedOfferIsRefusedAsync()
    {
        var (trader, partner) = await OpenTradeAsync().ConfigureAwait(false);
        var item = CreateItem();
        await trader.Inventory!.AddItemAsync(FirstSlot, item).ConfigureAwait(false);
        var move = new MoveItemAction();
        await move.MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        await move.MoveItemAsync(trader, 0, Storages.Trade, FirstSlot, Storages.Inventory).ConfigureAwait(false);

        await new TradeButtonAction().TradeButtonChangedAsync(partner, TradeButtonState.Checked).ConfigureAwait(false);

        Assert.That(partner.PlayerState.CurrentState, Is.EqualTo(PlayerState.TradeOpened));
    }

    /// <summary>
    /// Leaving the game in the middle of a trade gives back the offered item and zen.
    /// </summary>
    [Test]
    public async ValueTask LeavingTheGameDuringATradeReturnsTheOfferAsync()
    {
        var (trader, partner) = await OpenTradeAsync().ConfigureAwait(false);
        var item = CreateItem();
        var inventory = trader.Inventory!;
        var wallet = trader.SelectedCharacter!.Inventory!;
        trader.Money = 1000;
        await inventory.AddItemAsync(FirstSlot, item).ConfigureAwait(false);
        trader.BackupInventory = new BackupItemStorage(inventory.ItemStorage);
        await new MoveItemAction().MoveItemAsync(trader, FirstSlot, Storages.Inventory, 0, Storages.Trade).ConfigureAwait(false);
        await new TradeMoneyAction().TradeMoneyAsync(trader, 900).ConfigureAwait(false);

        await trader.RemoveFromGameAsync().ConfigureAwait(false);

        Assert.That(inventory.GetItem(FirstSlot), Is.SameAs(item));
        Assert.That(wallet.Money, Is.EqualTo(1000));
        Assert.That(partner.PlayerState.CurrentState, Is.EqualTo(PlayerState.EnteredWorld));
    }

    private static async ValueTask<(Player Trader, Player Partner)> OpenTradeAsync()
    {
        var trader = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var partner = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        await new TradeRequestAction().RequestTradeAsync(trader, partner).ConfigureAwait(false);
        await new TradeAcceptAction().HandleTradeAcceptAsync(partner, true).ConfigureAwait(false);
        return (trader, partner);
    }

    private static NonPlayerCharacter CreateCraftingNpc()
    {
        var definition = new Mock<MonsterDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.ItemCraftings).Returns(new List<ItemCrafting> { new Mock<ItemCrafting>().Object });
        definition.Setup(d => d.Quests).Returns(new List<MUnique.OpenMU.DataModel.Configuration.Quests.QuestDefinition>());
        definition.Object.NpcWindow = NpcWindow.ChaosMachine;
        definition.Object.ObjectKind = NpcObjectKind.PassiveNpc;
        return new NonPlayerCharacter(null!, definition.Object, null!);
    }

    private static Item CreateItem()
    {
        var item = new Mock<Item>();
        item.SetupAllProperties();
        item.Setup(i => i.ItemOptions).Returns(new List<ItemOptionLink>());
        item.Setup(i => i.ItemSetGroups).Returns(new List<ItemOfItemSet>());
        item.Object.Definition = new ItemDefinition { Width = 1, Height = 1, Durability = 10, IsDroppable = true, IsTradable = true };
        item.Object.Durability = 1;
        return item.Object;
    }
}
