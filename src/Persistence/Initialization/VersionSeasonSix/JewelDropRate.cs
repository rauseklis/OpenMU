// <copyright file="JewelDropRate.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// An ordinary monster drops a jewel with a chance of 0.085 %. For that, the jewel drop group contains only jewels
/// (no Ale, pets or Town Portal Scroll, which still drop as random items) and has a chance of 0.085 %.
/// </summary>
public sealed class JewelDropRate(IContext context, GameConfiguration configuration) : InitializerBase(context, configuration)
{
    /// <summary>The chance of the jewel drop group.</summary>
    public const double Chance = 0.00085; // 15 % less than the 0.1 % of update 234

    private static readonly (byte Group, short Number)[] NonJewels =
    [
        (13, 0), // Guardian Angel
        (13, 1), // Imp
        (13, 2), // Horn of Uniria
        (14, 9), // Ale
        (14, 10), // Town Portal Scroll
    ];

    /// <inheritdoc />
    public override void Initialize()
    {
        var id = GuidHelper.CreateGuid<DropItemGroup>(4);
        var jewels = this.GameConfiguration.DropItemGroups.First(group => group.GetId() == id);
        foreach (var item in jewels.PossibleItems.Where(item => NonJewels.Contains((item.Group, item.Number))).ToList())
        {
            jewels.PossibleItems.Remove(item);
        }

        jewels.Chance = Chance;
    }
}
