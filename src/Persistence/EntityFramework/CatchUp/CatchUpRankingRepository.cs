// <copyright file="CatchUpRankingRepository.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.EntityFramework.CatchUp;

using System.Threading;
using Microsoft.EntityFrameworkCore;
using MUnique.OpenMU.Persistence.CatchUp;

/// <summary>
/// Reads the catch-up ranking with one read-only query, the same order as the public player ranking of the website.
/// </summary>
public sealed class CatchUpRankingRepository : ICatchUpRankingRepository
{
    // The ids of the stat attribute definitions (see GameLogic.Attributes.Stats; the website ranking pins the same ones).
    private static readonly Guid LevelId = new("560931AD-0901-4342-B7F4-FD2E2FCC0563");
    private static readonly Guid MasterLevelId = new("70CD8C10-391A-4C51-9AA4-A854600E3A9F");
    private static readonly Guid ResetsId = new("89A891A7-F9F9-4AB5-AF36-12056E53A5F7");

    private readonly Func<EntityDataContext> _contextFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="CatchUpRankingRepository"/> class.
    /// </summary>
    /// <param name="contextFactory">An optional isolated context factory.</param>
    public CatchUpRankingRepository(Func<EntityDataContext>? contextFactory = null)
    {
        this._contextFactory = contextFactory ?? (() => new EntityDataContext());
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Guid>> GetRankedCharacterIdsAsync(byte serverId, IReadOnlyCollection<string> excludedLoginNames, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(excludedLoginNames);

        // Lower-cased to match the plug-in, which compares the excluded login names case-insensitively
        // (CatchUpExperiencePlugIn.IsExcluded uses OrdinalIgnoreCase). Without this an excluded account
        // typed in another case would keep its slot in the ranking and push the others one place down.
        var excluded = excludedLoginNames.Select(name => name.ToLowerInvariant()).ToArray();
        await using var context = this._contextFactory();
        return await context.Database.SqlQuery<Guid>($"""
            SELECT c."Id" AS "Value"
            FROM data."Character" c
            JOIN data."Account" a ON a."Id" = c."AccountId"
            LEFT JOIN data."StatAttribute" lv ON lv."CharacterId" = c."Id" AND lv."DefinitionId" = {LevelId}
            LEFT JOIN data."StatAttribute" rs ON rs."CharacterId" = c."Id" AND rs."DefinitionId" = {ResetsId}
            LEFT JOIN data."StatAttribute" ml ON ml."CharacterId" = c."Id" AND ml."DefinitionId" = {MasterLevelId}
            WHERE a."IsTemplate" = false AND a."IsBot" = false AND a."State" = 0 AND c."CharacterStatus" = 0
              AND c."GameServerId" = {(short)serverId}
              AND NOT (lower(a."LoginName") = ANY({excluded}))
            ORDER BY COALESCE(rs."Value", 0) DESC, COALESCE(ml."Value", 0) DESC, COALESCE(lv."Value", 1) DESC,
                     c."Experience" DESC, c."Name"
            """).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}
