// <copyright file="AccountQuestClaim.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.DataModel.Entities;

/// <summary>
/// Remembers that the valuable rewards of a quest were already paid to a character of the account.
/// </summary>
public class AccountQuestClaim
{
    /// <summary>
    /// Gets or sets the group of the claimed quest.
    /// </summary>
    public short Group { get; set; }

    /// <summary>
    /// Gets or sets the number of the claimed quest.
    /// </summary>
    public short Number { get; set; }
}
