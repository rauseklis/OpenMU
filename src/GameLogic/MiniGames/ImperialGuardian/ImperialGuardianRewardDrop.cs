// <copyright file="ImperialGuardianRewardDrop.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;

/// <summary>
/// One possible reward drop of a completed imperial guardian event.
/// </summary>
public class ImperialGuardianRewardDrop
{
    /// <summary>
    /// Gets or sets the name of the reward, e.g. for the logs.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the chance of a reward drop to be this reward, between 0 and 1.
    /// </summary>
    public double Chance { get; set; }

    /// <summary>
    /// Gets or sets the item level of the dropped item, e.g. 11 for a Box of Kundun +4.
    /// </summary>
    public byte ItemLevel { get; set; }

    /// <summary>
    /// Gets or sets the possible items, of which one is chosen with an equal chance.
    /// </summary>
    public IList<ImperialGuardianRewardItem> Items { get; set; } = new List<ImperialGuardianRewardItem>();
}
