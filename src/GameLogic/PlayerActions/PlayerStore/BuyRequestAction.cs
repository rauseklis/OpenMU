// <copyright file="BuyRequestAction.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.PlayerStore;

using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.Views;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// Action to buy an item from another player shop.
/// </summary>
public class BuyRequestAction
{
    private static readonly TimeSpan MaximumWaitForSeller = TimeSpan.FromSeconds(3);

    private readonly CloseStoreAction _closeStoreAction = new();

    /// <summary>
    /// Saves both players right after a sale. The item is stored in an own step while the zen only changed in
    /// memory; without this save, a stop of the server shortly after could keep the item moved but not the payment.
    /// A failing save is logged only; the next regular save retries.
    /// </summary>
    /// <param name="buyer">The buyer.</param>
    /// <param name="seller">The seller.</param>
    private static async ValueTask SaveAfterSaleAsync(Player buyer, Player seller)
    {
        foreach (var player in new[] { buyer, seller })
        {
            try
            {
                if (!await player.SaveProgressWithTimeLimitAsync().ConfigureAwait(false))
                {
                    player.Logger.LogWarning("Saving {Player} after a sale in a personal store did not succeed; the next regular save will retry.", player);
                }
            }
            catch (Exception ex)
            {
                player.Logger.LogError(ex, "Saving {Player} after a sale in a personal store failed; the next regular save will retry.", player);
            }
        }
    }

    /// <summary>
    /// Buys the item from another player shop.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="requestedPlayer">The requested player.</param>
    /// <param name="slot">The slot.</param>
    public async ValueTask BuyItemAsync(Player player, Player requestedPlayer, byte slot)
    {
        using var loggerScope = player.Logger.BeginScope(this.GetType());
        if (requestedPlayer.IsTemplatePlayer || player.IsTemplatePlayer)
        {
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.ItemBlock, null)).ConfigureAwait(false);
            return;
        }

        if (ReferenceEquals(player, requestedPlayer))
        {
            return;
        }

        if (!(requestedPlayer.ShopStorage?.StoreOpen ?? false))
        {
            player.Logger.LogDebug("Store not open, Character {0}", requestedPlayer.SelectedCharacter?.Name);
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.ShopNotOpened, null)).ConfigureAwait(false);
            return;
        }

        if (slot < InventoryConstants.FirstStoreItemSlotIndex)
        {
            player.Logger.LogWarning("Store Slot too low: {0}, possible hacker", slot);
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.InvalidShopSlot, null)).ConfigureAwait(false);
            return;
        }

        var item = requestedPlayer.ShopStorage.GetItem(slot);
        if (item?.StorePrice is null)
        {
            player.Logger.LogDebug("Item unavailable, Slot {0}", slot);
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.NameMismatchOrPriceMissing, null)).ConfigureAwait(false);
            return;
        }

        // Checked here, and not only when the item is moved into the store: the store may
        // contain it since before the item rules existed.
        if (item.Definition is { IsPersonalStoreSellable: false })
        {
            player.Logger.LogWarning(
                "Player {0} tried to buy {1} from the store of {2}, which its item definition doesn't allow to sell in a personal store.",
                player,
                item,
                requestedPlayer);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.ItemCannotBeSoldInPersonalStore)).ConfigureAwait(false);
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.ItemBlock, null)).ConfigureAwait(false);
            return;
        }

        var itemPrice = item.StorePrice.Value;

        if (player.Money < itemPrice)
        {
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.LackOfMoney, null)).ConfigureAwait(false);
            return;
        }

        // Check Inv Space
        var freeslot = player.Inventory?.CheckInvSpace(item);
        if (freeslot is null)
        {
            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.MoneyOverflowOrNotEnoughSpace, null)).ConfigureAwait(false);
            await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.InventoryNotEnoughSpace)).ConfigureAwait(false);
            return;
        }

        var requestedItem = item;
        bool itemSold = false;

        // The seller must not drop, sell or use the item while it changes hands.
        using (var sellerLock = await requestedPlayer.RequestLock.TryLockAsync(MaximumWaitForSeller).ConfigureAwait(false))
        {
            if (sellerLock is null)
            {
                await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.ItemBlock, null)).ConfigureAwait(false);
                return;
            }

            using (await requestedPlayer.ShopStorage.StoreLock.LockAsync())
            {
                if (!requestedPlayer.ShopStorage.StoreOpen)
                {
                    player.Logger.LogDebug("Store not open anymore, Character {0}", requestedPlayer.SelectedCharacter?.Name);
                    await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.ShopNotOpened, null)).ConfigureAwait(false);
                    return;
                }

                item = requestedPlayer.ShopStorage.GetItem(slot);
                if (item is null)
                {
                    await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.InvalidShopSlot, null)).ConfigureAwait(false);
                    return;
                }

                // The seller must not be able to swap the item or its price while the purchase is on its way.
                if (!ReferenceEquals(item, requestedItem)
                    || item.StorePrice != itemPrice
                    || item.Definition is { IsPersonalStoreSellable: false })
                {
                    await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.NameMismatchOrPriceMissing, null)).ConfigureAwait(false);
                    return;
                }

                // Everything which would make adding the item to the inventory fail is checked again here, under the
                // lock and before any zen moves: the free space was only checked before the lock, and an item whose
                // rental ran out can not be added to an inventory at all.
                if (item.IsRentalExpired())
                {
                    await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.ItemBlock, null)).ConfigureAwait(false);
                    return;
                }

                freeslot = player.Inventory?.CheckInvSpace(item);
                if (freeslot is null)
                {
                    await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.MoneyOverflowOrNotEnoughSpace, null)).ConfigureAwait(false);
                    await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.InventoryNotEnoughSpace)).ConfigureAwait(false);
                    return;
                }

                player.Logger.LogDebug("BuyRequest, Item Price: {0}", itemPrice);
                if (player.TryRemoveMoney(itemPrice))
                {
                    if (requestedPlayer.TryAddMoney(itemPrice))
                    {
                        using var itemContext = requestedPlayer.GameContext.PersistenceContextProvider.CreateNewTradeContext();
                        itemContext.Attach(item);
                        await requestedPlayer.ShopStorage.RemoveItemAsync(item).ConfigureAwait(false);
                        await requestedPlayer.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
                        await requestedPlayer.InvokeViewPlugInAsync<IItemSoldByPlayerShopPlugIn>(p => p.ItemSoldByPlayerShopAsync(slot, player)).ConfigureAwait(false);
                        await requestedPlayer.InvokeViewPlugInAsync<IItemRemovedPlugIn>(p => p.RemoveItemAsync(slot)).ConfigureAwait(false);
                        item.ItemSlot = (byte)freeslot;
                        item.StorePrice = null;
                        if (!await player.Inventory!.AddItemAsync(item).ConfigureAwait(false))
                        {
                            // Not expected after the checks above. The zen is given back so that nobody pays for an item
                            // which was not received; the item is put back into the seller's inventory if it has room.
                            player.Logger.LogCritical("The item {Item} sold by {Seller} could not be added to the inventory of {Buyer}; refunding the purchase.", item, requestedPlayer, player);
                            if (requestedPlayer.TryRemoveMoney(itemPrice))
                            {
                                player.TryAddMoney(itemPrice);
                            }

                            await requestedPlayer.Inventory!.AddItemAsync(item).ConfigureAwait(false);
                            await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.MoneyOverflowOrNotEnoughSpace, null)).ConfigureAwait(false);
                            await player.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
                            await requestedPlayer.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
                            return;
                        }

                        requestedPlayer.PersistenceContext.Detach(item);
                        await itemContext.SaveChangesAsync().ConfigureAwait(false);
                        player.PersistenceContext.Attach(item);
                        await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.Success, item)).ConfigureAwait(false);
                        await player.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
                        itemSold = true;

                        player.GameContext.PlugInManager.GetPlugInPoint<IItemSoldToOtherPlayerPlugIn>()?.ItemSold(requestedPlayer, item, player);
                        ItemCustodyPlugIn.Report(player.GameContext, Combat.CustodyEventKind.ZenTraded, item, player.SelectedCharacter, player.Name, requestedPlayer.SelectedCharacter, requestedPlayer.Name, itemPrice);
                    }
                    else
                    {
                        await player.InvokeViewPlugInAsync<IPlayerShopBuyRequestResultPlugIn>(p => p.ShowResultAsync(requestedPlayer, ItemBuyResult.MoneyOverflowOrNotEnoughSpace, null)).ConfigureAwait(false);
                        await player.ShowLocalizedBlueMessageAsync(nameof(PlayerMessage.SellerInventoryFull)).ConfigureAwait(false);
                        player.TryAddMoney(itemPrice);
                    }
                }
            }
        }

        if (itemSold)
        {
            await SaveAfterSaleAsync(player, requestedPlayer).ConfigureAwait(false);

            if (requestedPlayer.ShopStorage.Items.Any())
            {
                // this update may be sent to other players as well which are currently looking at the store
                await player.InvokeViewPlugInAsync<Views.PlayerShop.IShowShopItemListPlugIn>(p => p.ShowShopItemListAsync(requestedPlayer, true)).ConfigureAwait(false);
            }
            else
            {
                await this._closeStoreAction.CloseStoreAsync(requestedPlayer).ConfigureAwait(false);
            }
        }
    }
}