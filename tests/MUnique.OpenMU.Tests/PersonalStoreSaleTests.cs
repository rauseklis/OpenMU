// <copyright file="PersonalStoreSaleTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.PlayerStore;
using MUnique.OpenMU.GameLogic.Views.Inventory;

/// <summary>
/// Tests the purchase of an item from a personal store.
/// </summary>
[TestFixture]
public class PersonalStoreSaleTests
{
    private const int Price = 300;

    /// <summary>
    /// A normal sale moves the item and the zen, and both players are saved right away, so that the items and the
    /// payment do not drift apart if the server stops soon afterwards.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SaleMovesItemAndZenAndSavesBothPlayersAsync()
    {
        var (buyer, seller, item) = await CreateStoreAsync().ConfigureAwait(false);
        var buyerSaves = buyer.SavesCompleted;
        var sellerSaves = seller.SavesCompleted;

        await new BuyRequestAction().BuyItemAsync(buyer, seller, (byte)InventoryConstants.FirstStoreItemSlotIndex).ConfigureAwait(false);

        Assert.That(buyer.Money, Is.EqualTo(1000 - Price));
        Assert.That(seller.Money, Is.EqualTo(500 + Price));
        Assert.That(buyer.Inventory!.Items, Does.Contain(item));
        Assert.That(seller.ShopStorage!.Items, Is.Empty);
        Assert.That(buyer.SavesCompleted, Is.GreaterThan(buyerSaves), "buyer saved after the sale");
        Assert.That(seller.SavesCompleted, Is.GreaterThan(sellerSaves), "seller saved after the sale");
    }

    /// <summary>
    /// An item whose rental ran out can not be added to the inventory of the buyer, so it must not be sold:
    /// nobody is charged and the item stays in the store.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ExpiredRentalItemIsNotSoldAsync()
    {
        var (buyer, seller, item) = await CreateStoreAsync().ConfigureAwait(false);
        item.RentalExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1);

        await new BuyRequestAction().BuyItemAsync(buyer, seller, (byte)InventoryConstants.FirstStoreItemSlotIndex).ConfigureAwait(false);

        Assert.That(buyer.Money, Is.EqualTo(1000), "the buyer is not charged");
        Assert.That(seller.Money, Is.EqualTo(500));
        Assert.That(seller.ShopStorage!.Items, Does.Contain(item), "the item stays in the store");
        Assert.That(buyer.Inventory!.Items, Does.Not.Contain(item));
    }

    /// <summary>
    /// A buyer without room for the item is not charged and the item stays in the store.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task BuyerWithoutSpaceIsNotChargedAsync()
    {
        var (buyer, seller, item) = await CreateStoreAsync().ConfigureAwait(false);
        item.Definition!.Width = 8;
        item.Definition.Height = 8;
        for (byte slot = 12; slot < 76; slot++)
        {
            var filler = NewItem();
            if (!await buyer.Inventory!.AddItemAsync(slot, filler).ConfigureAwait(false))
            {
                break;
            }
        }

        await new BuyRequestAction().BuyItemAsync(buyer, seller, (byte)InventoryConstants.FirstStoreItemSlotIndex).ConfigureAwait(false);

        Assert.That(buyer.Money, Is.EqualTo(1000));
        Assert.That(seller.ShopStorage!.Items, Does.Contain(item));
    }

    /// <summary>
    /// Two players who buy from each other at the same moment must not end up waiting for each other forever.
    /// Each of them runs the purchase while holding their own save lock, like a request from the network does.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task BuyingFromEachOtherAtTheSameTimeDoesNotFreezeAsync()
    {
        var (first, second, itemOfSecond) = await CreateStoreAsync().ConfigureAwait(false);
        var itemOfFirst = NewItem();
        itemOfFirst.StorePrice = Price;
        Assert.That(await first.ShopStorage!.AddItemAsync((byte)InventoryConstants.FirstStoreItemSlotIndex, itemOfFirst).ConfigureAwait(false), Is.True);
        first.ShopStorage.StoreOpen = true;

        var bothBusy = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var busy = 0;
        Task BuyAsync(Player buyer, Player seller) => Task.Run(async () => await buyer.RunPersistenceExclusiveAsync(async () =>
        {
            if (System.Threading.Interlocked.Increment(ref busy) == 2)
            {
                bothBusy.SetResult();
            }

            await bothBusy.Task.ConfigureAwait(false);
            await new BuyRequestAction().BuyItemAsync(buyer, seller, (byte)InventoryConstants.FirstStoreItemSlotIndex).ConfigureAwait(false);
        }).ConfigureAwait(false));

        var purchases = Task.WhenAll(BuyAsync(first, second), BuyAsync(second, first));
        var done = await Task.WhenAny(purchases, Task.Delay(TimeSpan.FromSeconds(20))).ConfigureAwait(false);
        Assert.That(done, Is.SameAs(purchases), "the two players are waiting for each other");
        await purchases.ConfigureAwait(false);

        Assert.That(first.Inventory!.Items, Does.Contain(itemOfSecond));
        Assert.That(second.Inventory!.Items, Does.Contain(itemOfFirst));
        Assert.That(first.Money + second.Money, Is.EqualTo(1500));
    }

    /// <summary>
    /// A purchase waits until the seller finished what they are doing, e.g. dropping the item which is being bought.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PurchaseWaitsForTheRunningActionOfTheSellerAsync()
    {
        var (buyer, seller, item) = await CreateStoreAsync().ConfigureAwait(false);
        var sellerIsBusy = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishAction = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sellerAction = Task.Run(async () => await seller.RunRequestExclusiveAsync(async () =>
        {
            sellerIsBusy.SetResult();
            await finishAction.Task.ConfigureAwait(false);
        }).ConfigureAwait(false));
        await sellerIsBusy.Task.ConfigureAwait(false);

        var purchase = Task.Run(async () => await new BuyRequestAction().BuyItemAsync(buyer, seller, (byte)InventoryConstants.FirstStoreItemSlotIndex).ConfigureAwait(false));
        await Task.Delay(300).ConfigureAwait(false);

        Assert.That(seller.ShopStorage!.Items, Does.Contain(item), "the item must not leave while the seller is busy");
        Assert.That(buyer.Money, Is.EqualTo(1000));

        finishAction.SetResult();
        await sellerAction.ConfigureAwait(false);
        await purchase.WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);

        Assert.That(buyer.Inventory!.Items, Does.Contain(item));
        Assert.That(buyer.Money, Is.EqualTo(1000 - Price));
    }

    /// <summary>
    /// When the seller stays busy, the purchase is given up and nothing changes hands.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task PurchaseIsGivenUpWhenTheSellerStaysBusyAsync()
    {
        var (buyer, seller, item) = await CreateStoreAsync().ConfigureAwait(false);
        var sellerIsBusy = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishAction = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var sellerAction = Task.Run(async () => await seller.RunRequestExclusiveAsync(async () =>
        {
            sellerIsBusy.SetResult();
            await finishAction.Task.ConfigureAwait(false);
        }).ConfigureAwait(false));
        await sellerIsBusy.Task.ConfigureAwait(false);

        await new BuyRequestAction().BuyItemAsync(buyer, seller, (byte)InventoryConstants.FirstStoreItemSlotIndex).AsTask().WaitAsync(TimeSpan.FromSeconds(20)).ConfigureAwait(false);

        Assert.That(seller.ShopStorage!.Items, Does.Contain(item));
        Assert.That(buyer.Inventory!.Items, Does.Not.Contain(item));
        Assert.That(buyer.Money, Is.EqualTo(1000));
        Assert.That(seller.Money, Is.EqualTo(500));

        finishAction.SetResult();
        await sellerAction.ConfigureAwait(false);
    }

    private static Item NewItem()
    {
        var mock = new Mock<Item>();
        mock.SetupAllProperties();
        mock.Object.Definition = new ItemDefinition { Width = 1, Height = 1, IsPersonalStoreSellable = true };
        mock.Setup(i => i.ItemOptions).Returns(new List<ItemOptionLink>());
        return mock.Object;
    }

    private static async Task<(Player Buyer, Player Seller, Item Item)> CreateStoreAsync()
    {
        var buyer = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var seller = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        buyer.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        seller.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        buyer.Money = 1000;
        seller.Money = 500;

        var item = NewItem();
        item.StorePrice = Price;
        Assert.That(await seller.ShopStorage!.AddItemAsync((byte)InventoryConstants.FirstStoreItemSlotIndex, item).ConfigureAwait(false), Is.True);
        seller.ShopStorage.StoreOpen = true;
        return (buyer, seller, item);
    }
}
