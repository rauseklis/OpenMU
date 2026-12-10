// <copyright file="SessionIntegrityTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Pathfinding;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests that things which happen at the same time cannot damage what gets saved.
/// </summary>
[TestFixture]
public class SessionIntegrityTests
{
    /// <summary>
    /// A drop whose time runs out right after somebody picked it up must not delete the item.
    /// </summary>
    [Test]
    public async Task ExpiryDoesNotDeleteAnItemWhichWasPickedUpAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var destroyed = new DestroyedItems();
        player.GameContext.PlugInManager.RegisterPlugInAtPlugInPoint<IItemDestroyedPlugIn>(destroyed);
        var item = CreateItem();
        var drop = new DroppedItem(item, new Point(100, 100), player.CurrentMap!, player, null, true);

        var pickup = await drop.TryPickUpByAsync(player).ConfigureAwait(false);
        Assert.That(pickup.Success, Is.True);

        // The timer callback was already on its way when the item got picked up.
        await drop.ExpireAsync().ConfigureAwait(false);

        Assert.That(destroyed.Items, Is.Empty);
        Assert.That(player.Inventory!.Items, Does.Contain(item));
    }

    /// <summary>
    /// After the time ran out, the drop cannot be picked up anymore.
    /// </summary>
    [Test]
    public async Task ExpiredDropCannotBePickedUpAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var drop = new DroppedItem(CreateItem(), new Point(100, 100), player.CurrentMap!, player, null, true);

        await drop.ExpireAsync().ConfigureAwait(false);
        var pickup = await drop.TryPickUpByAsync(player).ConfigureAwait(false);

        Assert.That(pickup.Success, Is.False);
    }

    /// <summary>
    /// A kick from outside waits until the action which the player is performing right now is done.
    /// </summary>
    [Test]
    public async Task DisconnectWaitsForTheRunningActionAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var actionStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishAction = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var action = Task.Run(() => player.RunPersistenceExclusiveAsync(async () =>
        {
            actionStarted.SetResult();
            await finishAction.Task.ConfigureAwait(false);
        }).AsTask());
        await actionStarted.Task.ConfigureAwait(false);

        var disconnect = player.DisconnectAsync().AsTask();
        await Task.Delay(200).ConfigureAwait(false);

        Assert.That(disconnect.IsCompleted, Is.False);
        Assert.That(player.SelectedCharacter, Is.Not.Null, "The character must not be unloaded under a running action.");

        finishAction.SetResult();
        await action.ConfigureAwait(false);
        await disconnect.WaitAsync(TimeSpan.FromSeconds(10)).ConfigureAwait(false);

        Assert.That(player.SelectedCharacter, Is.Null);
    }

    private static Item CreateItem()
    {
        return new Item
        {
            Definition = new ItemDefinition { Width = 1, Height = 1, Name = new MUnique.OpenMU.Interfaces.LocalizedString("Ring") },
            Durability = 1,
        };
    }

    [PlugIn]
    [Guid("6B0D2C55-0A86-4B35-9E0C-1E0F3A0C6D21")]
    private class DestroyedItems : IItemDestroyedPlugIn
    {
        public List<Item> Items { get; } = new();

        public void ItemDestroyed(Item item) => this.Items.Add(item);
    }
}
