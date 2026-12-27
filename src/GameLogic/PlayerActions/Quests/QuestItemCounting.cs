// <copyright file="QuestItemCounting.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlayerActions.Quests;

using MUnique.OpenMU.DataModel.Configuration.Items;

/// <summary>
/// Counts quest items, which may lie in the inventory as single items or as stacks.
/// </summary>
public static class QuestItemCounting
{
    /// <summary>
    /// Gets the number of pieces of the item: a stack counts with all of them.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The number of pieces.</returns>
    public static int Pieces(this Item item) => item.IsStackable() ? (int)item.Durability : 1;

    /// <summary>
    /// Counts the pieces of an item which the player carries in the inventory.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="definition">The item.</param>
    /// <returns>The number of pieces.</returns>
    public static int CountPieces(this Player player, ItemDefinition? definition)
        => player.Inventory?.Items.Where(item => Equals(item.Definition, definition)).Sum(item => item.Pieces()) ?? 0;
}
