// <copyright file="CatchUpExperienceConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// Configuration for the <see cref="CatchUpExperiencePlugIn"/>.
/// </summary>
public class CatchUpExperienceConfiguration
{
    /// <summary>
    /// Gets or sets the internal id of the only game server on which the catch-up experience is applied.
    /// The default is 0, the 500x server. If empty, it is applied on every game server (each with its own ranking).
    /// </summary>
    public byte? OnlyServerId { get; set; } = 0;

    /// <summary>
    /// Gets or sets how often the ranking is read again, in minutes. The ranking is never read per kill.
    /// </summary>
    public int RefreshMinutes { get; set; } = 5;

    /// <summary>
    /// Gets or sets the bands of the table. A character gets the multiplier of the last band whose
    /// <see cref="CatchUpExperienceBand.FromPlace"/> is not behind its place. Places before the first band get no bonus.
    /// </summary>
    public List<CatchUpExperienceBand> Bands { get; set; } =
    [
        new(1, 1.0f),
        new(11, 1.05f),
        new(30, 1.10f),
        new(60, 1.15f),
        new(100, 1.25f),
    ];

    /// <summary>
    /// Gets or sets the login names of accounts which are not ranked and get no bonus (for example test accounts).
    /// Game master, banned, bot and template accounts are never ranked, they need no entry here.
    /// </summary>
    public List<string> ExcludedAccounts { get; set; } = [];
}
