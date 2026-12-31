// <copyright file="ShopRings.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic;

/// <summary>
/// The rings which are sold in the X shop: the Wizard's Ring and the Panda and Skeleton transformation rings.
/// Only one of them gives its bonus at a time.
/// </summary>
internal static class ShopRings
{
    private const byte RingGroup = 13;

    private const short WizardRing = 20;

    private const short PandaRing = 76;

    private const short SkeletonRing = 122;

    /// <summary>Determines whether the item is one of the shop rings.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True for a Wizard's, Panda or Skeleton ring. The event rings of other levels do not count.</returns>
    public static bool IsShopRing(Item? item)
        => item?.Definition is { Group: RingGroup } definition
           && (definition.Number is PandaRing or SkeletonRing || (definition.Number == WizardRing && item.Level == 0));

    /// <summary>Determines whether the item is the Skeleton transformation ring.</summary>
    /// <param name="item">The item.</param>
    /// <returns>True for the Skeleton transformation ring.</returns>
    public static bool IsSkeletonRing(Item item) => item.Definition is { Group: RingGroup, Number: SkeletonRing };

    /// <summary>
    /// Determines whether the worn ring gives nothing, because another shop ring is already active in the first ring slot.
    /// </summary>
    /// <param name="item">The worn item.</param>
    /// <param name="equippedItems">All worn items.</param>
    /// <returns>True when the bonus of this ring must not be applied.</returns>
    public static bool IsIdle(Item item, IEnumerable<Item> equippedItems)
        => item.ItemSlot == InventoryConstants.Ring2Slot
           && IsShopRing(item)
           && equippedItems.Any(other => other.ItemSlot == InventoryConstants.Ring1Slot
                                         && IsShopRing(other)
                                         && other.Durability > 0
                                         && !other.IsRentalExpired());
}
