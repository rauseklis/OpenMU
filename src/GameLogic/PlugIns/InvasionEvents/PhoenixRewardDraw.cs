// <copyright file="PhoenixRewardDraw.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// The outcome of the Phoenix reward decision.
/// </summary>
/// <typeparam name="TKey">The type which identifies a player.</typeparam>
/// <param name="Winner">The player with the most damage, who gets a feather directly into the inventory; <c>null</c> if nobody qualified.</param>
/// <param name="GroundFeathers">The number of feathers which fall on the ground for everybody to fight over.</param>
public readonly record struct PhoenixReward<TKey>(TKey? Winner, int GroundFeathers)
    where TKey : class;

/// <summary>
/// Decides who gets the Loch's Feathers when the event boss is killed: the player with the most damage (if it is at least
/// the minimum share of the boss's health) is guaranteed the first one in the inventory; every other player who took a real
/// part in the fight adds one more feather which falls on the ground, up to the feather count.
/// </summary>
public static class PhoenixRewardDraw
{
    /// <summary>
    /// Decides the reward.
    /// </summary>
    /// <typeparam name="TKey">The type which identifies a player.</typeparam>
    /// <param name="damage">The damage which each player dealt to the boss.</param>
    /// <param name="bossMaxHealth">The maximum health of the boss.</param>
    /// <param name="minimumShare">The share of the maximum health (0.25 = 25 %) which the top player has to deal, inclusive.</param>
    /// <param name="participationShare">The share of the maximum health which another player has to deal to count as a participant, inclusive.</param>
    /// <param name="featherCount">The total number of feathers (the one for the winner included).</param>
    /// <returns>The winner and the number of feathers on the ground.</returns>
    public static PhoenixReward<TKey> Decide<TKey>(IReadOnlyDictionary<TKey, long> damage, long bossMaxHealth, double minimumShare, double participationShare, int featherCount)
        where TKey : class
    {
        if (featherCount <= 0 || damage.Count == 0)
        {
            return default;
        }

        var top = damage.OrderByDescending(pair => pair.Value).First();
        if (top.Value <= 0 || top.Value < minimumShare * bossMaxHealth)
        {
            return default;
        }

        var participants = damage.Count(pair => !ReferenceEquals(pair.Key, top.Key) && pair.Value > 0 && pair.Value >= participationShare * bossMaxHealth);
        return new PhoenixReward<TKey>(top.Key, Math.Min(featherCount - 1, participants));
    }
}
