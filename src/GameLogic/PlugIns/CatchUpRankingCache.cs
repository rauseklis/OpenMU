// <copyright file="CatchUpRankingCache.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Collections.Concurrent;

/// <summary>
/// Keeps the last read ranking of every game server in memory, so a kill never needs a database query.
/// </summary>
internal sealed class CatchUpRankingCache
{
    private readonly ConcurrentDictionary<byte, ServerRanking> _rankings = new();

    private readonly ConcurrentDictionary<byte, RefreshState> _refreshStates = new();

    /// <summary>
    /// Tries to get the place of a character.
    /// </summary>
    /// <param name="serverId">The game server id.</param>
    /// <param name="characterId">The character id.</param>
    /// <param name="place">The place; 1 is the best. A character which is not in the ranking yet (created after the last read) gets the last place.</param>
    /// <returns><c>False</c>, if the ranking of the server has not been read yet; Otherwise, <c>true</c>.</returns>
    public bool TryGetPlace(byte serverId, Guid characterId, out int place)
    {
        place = 0;
        if (!this._rankings.TryGetValue(serverId, out var ranking))
        {
            return false;
        }

        place = ranking.Places.TryGetValue(characterId, out var known) ? known : ranking.Places.Count + 1;
        return true;
    }

    /// <summary>
    /// Replaces the ranking of a game server.
    /// </summary>
    /// <param name="serverId">The game server id.</param>
    /// <param name="rankedCharacterIds">The character ids, the best first.</param>
    /// <param name="now">The time of the read.</param>
    public void Update(byte serverId, IReadOnlyList<Guid> rankedCharacterIds, DateTime now)
    {
        var places = new Dictionary<Guid, int>(rankedCharacterIds.Count);
        for (var index = 0; index < rankedCharacterIds.Count; index++)
        {
            places.TryAdd(rankedCharacterIds[index], index + 1);
        }

        this._rankings[serverId] = new ServerRanking(places);
        this.GetState(serverId).Finish(now);
    }

    /// <summary>
    /// Asks to start reading the ranking of a game server. Only one read per server runs at a time.
    /// </summary>
    /// <param name="serverId">The game server id.</param>
    /// <param name="now">The current time.</param>
    /// <param name="interval">The time between two reads.</param>
    /// <returns><c>True</c>, if the caller has to read the ranking now; Otherwise, <c>false</c>.</returns>
    public bool TryBeginRefresh(byte serverId, DateTime now, TimeSpan interval)
    {
        return this.GetState(serverId).TryBegin(now, interval);
    }

    /// <summary>
    /// Ends a read which failed. The next read is tried after the normal interval.
    /// </summary>
    /// <param name="serverId">The game server id.</param>
    /// <param name="now">The current time.</param>
    public void Fail(byte serverId, DateTime now)
    {
        this.GetState(serverId).Finish(now);
    }

    /// <summary>
    /// Forgets when the ranking was read, so the next check reads it again.
    /// </summary>
    public void ForceRefresh()
    {
        foreach (var state in this._refreshStates.Values)
        {
            state.Reset();
        }
    }

    private RefreshState GetState(byte serverId) => this._refreshStates.GetOrAdd(serverId, _ => new RefreshState());

    private sealed record ServerRanking(Dictionary<Guid, int> Places);

    private sealed class RefreshState
    {
        private readonly object _sync = new();
        private DateTime _lastRead = DateTime.MinValue;
        private bool _running;

        public bool TryBegin(DateTime now, TimeSpan interval)
        {
            lock (this._sync)
            {
                if (this._running || now - this._lastRead < interval)
                {
                    return false;
                }

                this._running = true;
                return true;
            }
        }

        public void Finish(DateTime now)
        {
            lock (this._sync)
            {
                this._lastRead = now;
                this._running = false;
            }
        }

        public void Reset()
        {
            lock (this._sync)
            {
                this._lastRead = DateTime.MinValue;
            }
        }
    }
}
