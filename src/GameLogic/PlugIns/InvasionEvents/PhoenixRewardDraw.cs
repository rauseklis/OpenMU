// <copyright file="PhoenixRewardDraw.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// Decides who gets the Loch's Feathers when the event Phoenix is killed: the player with the most damage
/// gets the first one, the others are drawn by lot, weighted by the damage which they dealt.
/// </summary>
public static class PhoenixRewardDraw
{
    /// <summary>
    /// Selects the winners.
    /// </summary>
    /// <typeparam name="TKey">The type which identifies a player.</typeparam>
    /// <param name="damage">The damage which each player dealt to the Phoenix.</param>
    /// <param name="phoenixMaxHealth">The maximum health of the Phoenix.</param>
    /// <param name="minimumShare">The share of the maximum health (0.25 = 25 %) which a player has to deal to qualify, inclusive.</param>
    /// <param name="featherCount">The maximum number of feathers. Unclaimed ones are simply not created.</param>
    /// <param name="nextInt">Returns a random number from 0 up to, but excluding, the given number.</param>
    /// <returns>The winners; the first one is the top damage dealer. Nobody appears twice.</returns>
    public static IReadOnlyList<TKey> SelectWinners<TKey>(IReadOnlyDictionary<TKey, long> damage, long phoenixMaxHealth, double minimumShare, int featherCount, Func<int, int> nextInt)
        where TKey : notnull
    {
        if (featherCount <= 0)
        {
            return [];
        }

        var threshold = minimumShare * phoenixMaxHealth;
        var candidates = damage
            .Where(pair => pair.Value > 0 && pair.Value >= threshold)
            .OrderByDescending(pair => pair.Value)
            .ToList();

        var winners = new List<TKey>(featherCount);
        if (candidates.Count == 0)
        {
            return winners;
        }

        winners.Add(candidates[0].Key);
        candidates.RemoveAt(0);

        while (winners.Count < featherCount && candidates.Count > 0)
        {
            // Scaled down so that the total always fits into an int.
            var total = candidates.Sum(pair => pair.Value / 1000 + 1);
            var roll = nextInt((int)Math.Min(total, int.MaxValue));
            var index = 0;
            long cumulative = 0;
            for (var i = 0; i < candidates.Count; i++)
            {
                cumulative += (candidates[i].Value / 1000) + 1;
                if (roll < cumulative)
                {
                    index = i;
                    break;
                }

                index = i;
            }

            winners.Add(candidates[index].Key);
            candidates.RemoveAt(index);
        }

        return winners;
    }
}
