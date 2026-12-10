// <copyright file="TradeOfferGuard.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Trade;

using System.Runtime.CompilerServices;
using MUnique.OpenMU.GameLogic.Views.Trade;

/// <summary>
/// Makes sure that a trade only completes with the offer which both sides have seen.
/// </summary>
internal static class TradeOfferGuard
{
    /// <summary>
    /// The time in which a confirmation is refused after the partner took something out of the offer.
    /// A confirmation which was already on its way could otherwise accept the smaller offer.
    /// </summary>
    private static readonly TimeSpan ReviewTime = TimeSpan.FromSeconds(2);

    private static readonly ConditionalWeakTable<ITrader, StrongBox<DateTime>> ReducedOffers = new();

    private static readonly ConditionalWeakTable<ITrader, ITrader> Requesters = new();

    /// <summary>
    /// Has to be called when a trader asked another one for a trade.
    /// </summary>
    /// <param name="requester">The trader who asked.</param>
    /// <param name="asked">The trader who has to answer.</param>
    public static void Asked(ITrader requester, ITrader asked)
    {
        Requesters.Remove(asked);
        Requesters.AddOrUpdate(requester, requester);
    }

    /// <summary>
    /// Determines whether the trader is the one who sent the last request, and therefore can't accept it.
    /// </summary>
    /// <param name="trader">The trader.</param>
    /// <returns><c>true</c>, if the trader is waiting for an answer.</returns>
    public static bool IsWaitingForAnswer(ITrader trader) => Requesters.TryGetValue(trader, out _);

    /// <summary>
    /// Has to be called after a trader changed the offer. Takes back the confirmation of the partner.
    /// </summary>
    /// <param name="trader">The trader who changed the offer.</param>
    /// <param name="isReduced">If set to <c>true</c>, something was taken out of the offer.</param>
    public static async ValueTask OfferChangedAsync(ITrader trader, bool isReduced)
    {
        if (trader.TradingPartner is not { } partner)
        {
            return;
        }

        if (isReduced)
        {
            ReducedOffers.AddOrUpdate(partner, new StrongBox<DateTime>(DateTime.UtcNow));
        }

        if (partner.PlayerState.CurrentState == PlayerState.TradeButtonPressed
            && await partner.PlayerState.TryAdvanceToAsync(PlayerState.TradeOpened).ConfigureAwait(false))
        {
            await partner.InvokeViewPlugInAsync<IChangeTradeButtonStatePlugIn>(p => p.ChangeTradeButtonStateAsync(TradeButtonState.Red)).ConfigureAwait(false);
            await trader.InvokeViewPlugInAsync<IChangeTradeButtonStatePlugIn>(p => p.ChangeTradeButtonStateAsync(TradeButtonState.Unchecked)).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Determines whether the confirmation of the trader comes too early after the offer of the partner got smaller.
    /// </summary>
    /// <param name="trader">The trader who confirms.</param>
    /// <returns><c>true</c>, if the confirmation has to be refused.</returns>
    public static bool IsConfirmationTooEarly(ITrader trader)
        => ReducedOffers.TryGetValue(trader, out var reducedAt) && DateTime.UtcNow - reducedAt.Value < ReviewTime;
}
