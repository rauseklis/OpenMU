// <copyright file="GoblinPointsReward.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

using MUnique.OpenMU.Persistence.CashShop;

/// <summary>
/// Gives a player Goblin Points of the Cash Shop as an event reward.
/// </summary>
public static class GoblinPointsReward
{
    /// <summary>
    /// Credits the Goblin Points to the account of the player and tells the player about it.
    /// A failure is logged and doesn't stop the event.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="goblinPoints">The Goblin Points. Nothing is given when it's 0 or less.</param>
    /// <param name="reason">The reason, which is saved with the credit.</param>
    /// <param name="logger">The logger.</param>
    /// <returns>Whether the points were credited.</returns>
    public static async ValueTask<bool> GiveAsync(Player player, int goblinPoints, string reason, ILogger logger)
    {
        if (goblinPoints <= 0)
        {
            return false;
        }

        try
        {
            var repository = player.GameContext.PersistenceContextProvider.CreateCashShopRepository();
            if (repository is null || player.Account is not Persistence.IIdentifiable account)
            {
                return false;
            }

            var credit = new CashShopBalance(GoblinPoints: goblinPoints);
            await repository.CreditAsync(account.Id, player.GetGameServerId(), Guid.NewGuid(), credit, $"{reason}: {player.Name}").ConfigureAwait(false);
            await player.ShowBlueMessageAsync($"You got {goblinPoints} Goblin Points.").ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not give {GoblinPoints} Goblin Points to {Player} ({Reason}).", goblinPoints, player.Name, reason);
            return false;
        }
    }
}
