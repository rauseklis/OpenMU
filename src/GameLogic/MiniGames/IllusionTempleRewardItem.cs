// <copyright file="IllusionTempleRewardItem.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames;

/// <summary>
/// An item which a winner of the illusion temple can get. It goes to the Jewel Bank of the winner.
/// </summary>
public class IllusionTempleRewardItem
{
    /// <summary>
    /// Gets or sets the name, only to make the configuration readable.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the item group.
    /// </summary>
    public byte Group { get; set; }

    /// <summary>
    /// Gets or sets the item number.
    /// </summary>
    public short Number { get; set; }

    /// <summary>
    /// Gets or sets the item level, e.g. the kind of a fruit.
    /// </summary>
    public byte Level { get; set; }

    /// <inheritdoc />
    public override string ToString() => string.IsNullOrEmpty(this.Name) ? $"({this.Group}, {this.Number}) +{this.Level}" : this.Name;
}
