// <copyright file="TemporaryItemReturn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.Persistence;

/// <summary>
/// Returns the items of a temporary storage (the offer of a trade, the content of a crafting window)
/// to the inventory.
/// </summary>
/// <remarks>
/// Only the items which are still in the temporary storage are moved. Everything else which happened to
/// the inventory in the meantime stays as it is, so nothing can exist twice afterwards.
/// </remarks>
internal static class TemporaryItemReturn
{
    /// <summary>
    /// Moves all items of the temporary storage back to the inventory, to their old slot if it is free.
    /// </summary>
    /// <param name="temporaryStorage">The temporary storage.</param>
    /// <param name="inventory">The inventory.</param>
    /// <param name="backup">The backup which knows the old slots, if there is one.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="ownerName">The name of the owner, for the log.</param>
    /// <param name="overflow">The storage which takes the items for which the inventory has no room anymore, like the personal store.</param>
    public static async ValueTask ReturnAsync(IStorage temporaryStorage, IStorage inventory, BackupItemStorage? backup, ILogger logger, string? ownerName, IStorage? overflow = null)
    {
        // Items which know their old slot go first, so that the others can't take it from them.
        var items = temporaryStorage.Items.ToList()
            .OrderByDescending(item => backup?.GetOriginalSlot(item) is not null)
            .ToList();
        foreach (var item in items)
        {
            try
            {
                await temporaryStorage.RemoveItemAsync(item).ConfigureAwait(false);
                if (backup?.GetOriginalSlot(item) is { } slot
                    && await inventory.AddItemAsync(slot, item).ConfigureAwait(false))
                {
                    continue;
                }

                if (await inventory.AddItemAsync(item).ConfigureAwait(false))
                {
                    continue;
                }

                // The inventory got filled up in the meantime. The item must not get lost because of that.
                item.StorePrice = null;
                if (overflow is not null && await overflow.AddItemAsync(item).ConfigureAwait(false))
                {
                    logger.LogWarning("No room in the inventory of {Owner}, put item {Item} into the personal store instead.", ownerName, item);
                }
                else
                {
                    logger.LogError("CRITICAL: Failed to return item {Item} to the inventory of {Owner}. Item id: {ItemId}", item, ownerName, item.GetId());
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error returning item {Item} to the inventory of {Owner}.", item, ownerName);
            }
        }
    }
}
