// <copyright file="CatchUpExperienceBand.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// One band of the catch-up experience table: from this place downwards the experience is multiplied by <see cref="Multiplier"/>.
/// </summary>
public class CatchUpExperienceBand
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CatchUpExperienceBand"/> class.
    /// </summary>
    public CatchUpExperienceBand()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="CatchUpExperienceBand"/> class.
    /// </summary>
    /// <param name="fromPlace">The first place of the band.</param>
    /// <param name="multiplier">The experience multiplier of the band.</param>
    public CatchUpExperienceBand(int fromPlace, float multiplier)
    {
        this.FromPlace = fromPlace;
        this.Multiplier = multiplier;
    }

    /// <summary>
    /// Gets or sets the first place (1 is the best character) which gets <see cref="Multiplier"/>.
    /// The band lasts until the next band starts.
    /// </summary>
    public int FromPlace { get; set; }

    /// <summary>
    /// Gets or sets the experience multiplier, for example 1.25 for 25 % more experience.
    /// </summary>
    public float Multiplier { get; set; } = 1;
}
