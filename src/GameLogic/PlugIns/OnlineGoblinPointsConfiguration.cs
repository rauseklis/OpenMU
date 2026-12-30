// <copyright file="OnlineGoblinPointsConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// The configuration of the <see cref="OnlineGoblinPointsPlugIn"/>.
/// </summary>
public class OnlineGoblinPointsConfiguration
{
    /// <summary>Gets or sets the time which has to be played for one reward.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Gets or sets the Goblin Points of one reward.</summary>
    public int GoblinPoints { get; set; } = 10;

    /// <summary>Gets or sets the most Goblin Points an account gets for its online time per day (UTC).</summary>
    public int DailyLimit { get; set; } = 600;
}
