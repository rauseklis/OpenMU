// <copyright file="ImperialGuardianRewardItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;

/// <summary>
/// An item of an <see cref="ImperialGuardianRewardDrop"/>, identified by its group and number.
/// </summary>
public class ImperialGuardianRewardItem
{
    /// <summary>
    /// Gets or sets the item group.
    /// </summary>
    public byte Group { get; set; }

    /// <summary>
    /// Gets or sets the item number.
    /// </summary>
    public short Number { get; set; }
}
