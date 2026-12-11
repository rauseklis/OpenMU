// <copyright file="ItemRepairPriceTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlayerActions.Items;

/// <summary>
/// Tests that repairing an item never pays the player.
/// </summary>
[TestFixture]
public class ItemRepairPriceTests
{
    private const byte Slot = 20;
    private const int StartMoney = 10_000_000;

    /// <summary>
    /// An item can have more durability than its maximum, e.g. after its level got lowered.
    /// Repairing it must not add money.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task RepairingItemAboveMaximumDurabilityDoesNotAddMoneyAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        player.Money = StartMoney;
        var item = CreateExpensiveItem();
        item.Durability = item.GetMaximumDurabilityOfOnePiece() + 12;
        await player.Inventory!.AddItemAsync(Slot, item).ConfigureAwait(false);

        await new ItemRepairAction().RepairItemAsync(player, Slot).ConfigureAwait(false);

        Assert.That(player.Money, Is.LessThanOrEqualTo(StartMoney));
    }

    /// <summary>
    /// A negative amount can't be removed, because that would add money.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NegativeAmountCannotBeRemovedAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.Money = StartMoney;

        var removed = player.TryRemoveMoney(-1000);

        Assert.That(removed, Is.False);
        Assert.That(player.Money, Is.EqualTo(StartMoney));
    }

    private static Item CreateExpensiveItem()
    {
        var definition = new Mock<ItemDefinition>();
        definition.SetupAllProperties();
        definition.Setup(d => d.BasePowerUpAttributes).Returns(new List<ItemBasePowerUpDefinition>());
        definition.Setup(d => d.PossibleItemOptions).Returns(new List<ItemOptionDefinition>());
        definition.Setup(d => d.PossibleItemSetGroups).Returns(new List<ItemSetGroup>());
        definition.Object.ItemSlot = new ItemSlotType();
        definition.Object.DropLevel = 100;
        definition.Object.Durability = 60;
        definition.Object.Height = 3;
        definition.Object.Width = 2;
        definition.Object.Group = 7;
        definition.Object.IsRepairable = true;

        var item = new Mock<Item>();
        item.SetupAllProperties();
        item.Setup(i => i.ItemOptions).Returns(new List<ItemOptionLink>());
        item.Setup(i => i.ItemSetGroups).Returns(new List<ItemOfItemSet>());
        item.Object.Definition = definition.Object;
        return item.Object;
    }
}
