// <copyright file="ICatchUpRankingRepository.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.CatchUp;

using System.Threading;

/// <summary>
/// Reads the ranking of the characters of one game server, which decides the catch-up experience bonus.
/// </summary>
public interface ICatchUpRankingRepository
{
    /// <summary>
    /// Gets the identifiers of the ranked characters of a game server, the best character first.
    /// The order is: resets, master level, level, experience, name. Game masters, banned, bot and template accounts
    /// and the accounts in <paramref name="excludedLoginNames"/> are not ranked.
    /// </summary>
    /// <param name="serverId">The identifier of the game server the characters live on.</param>
    /// <param name="excludedLoginNames">The login names of accounts which are not ranked.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The character identifiers, the first one has the place 1.</returns>
    Task<IReadOnlyList<Guid>> GetRankedCharacterIdsAsync(byte serverId, IReadOnlyCollection<string> excludedLoginNames, CancellationToken cancellationToken = default);
}
