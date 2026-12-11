// <copyright file="MerchantStockOverlapTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;

/// <summary>
/// Tests a storage whose items overlap, like the stock of a merchant with two items in the same slot.
/// The stock is shared by every instance of the merchant.
/// </summary>
[TestFixture]
public class MerchantStockOverlapTests
{
    /// <summary>
    /// The overlapping item moves to a free slot without changing the item list, which another map may be reading
    /// at the same moment.
    /// </summary>
    [Test]
    public void OverlappingItemMovesWithoutChangingTheList()
    {
        var first = NewItem(0);
        var second = NewItem(0);
        var items = new List<Item> { first, second };
        var itemStorage = new Mock<ItemStorage>();
        itemStorage.Setup(s => s.Items).Returns(items);

        // Reading the list fails if it gets changed in between.
        using var reader = items.GetEnumerator();
        Assert.That(reader.MoveNext(), Is.True);

        var storage = new Storage(64, itemStorage.Object);

        Assert.That(() => reader.MoveNext(), Throws.Nothing);
        Assert.That(items, Is.EquivalentTo(new[] { first, second }));
        Assert.That(storage.Items, Is.EquivalentTo(new[] { first, second }));
        Assert.That(first.ItemSlot, Is.Not.EqualTo(second.ItemSlot));
    }

    /// <summary>
    /// An item which is listed twice is only kept once.
    /// </summary>
    [Test]
    public void ItemListedTwiceIsKeptOnce()
    {
        var item = NewItem(0);
        var items = new List<Item> { item, item };
        var itemStorage = new Mock<ItemStorage>();
        itemStorage.Setup(s => s.Items).Returns(items);

        var storage = new Storage(64, itemStorage.Object);

        Assert.That(items, Is.EqualTo(new[] { item }));
        Assert.That(storage.Items, Is.EqualTo(new[] { item }));
    }

    private static Item NewItem(byte slot)
    {
        var mock = new Mock<Item>();
        mock.SetupAllProperties();
        mock.Object.Definition = new ItemDefinition { Width = 1, Height = 1 };
        mock.Object.ItemSlot = slot;
        return mock.Object;
    }
}
