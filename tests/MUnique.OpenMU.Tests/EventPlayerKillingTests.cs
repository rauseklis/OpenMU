// <copyright file="EventPlayerKillingTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlayerActions.MiniGames;

/// <summary>
/// Players can't harm each other in Blood Castle and Devil Square.
/// </summary>
[TestFixture]
public class EventPlayerKillingTests
{
    /// <summary>
    /// An attack on another participant of the event does nothing, outside of the event it still counts.
    /// </summary>
    /// <param name="type">The type of the event.</param>
    /// <returns>The task.</returns>
    [TestCase(MiniGameType.BloodCastle)]
    [TestCase(MiniGameType.DevilSquare)]
    public async Task ParticipantsCannotHarmEachOtherAsync(MiniGameType type)
    {
        var game = GameContextTestHelper.CreateGameContext();
        var attacker = await PlayerTestHelper.CreatePlayerAsync(game).ConfigureAwait(false);
        var target = await PlayerTestHelper.CreatePlayerAsync(game).ConfigureAwait(false);
        Assert.That(target.IsAttackBlockedByEvent(attacker), Is.False, "Outside of an event nothing changes.");

        await attacker.PlayerState.TryAdvanceToAsync(PlayerState.EnteredWorld).ConfigureAwait(false);
        attacker.IsAlive = true;
        attacker.Attributes![Stats.Level] = 100;
        using var context = game.PersistenceContextProvider.CreateNewContext();
        CreateEvent(context, game.Configuration, type);
        var ticket = context.CreateNew<Item>();
        ticket.Definition = context.CreateNew<ItemDefinition>();
        ticket.Definition.Group = 13;
        ticket.Definition.Number = type == MiniGameType.BloodCastle ? (short)47 : (short)46;
        ticket.Definition.Width = ticket.Definition.Height = 1;
        ticket.Durability = 1;
        await attacker.Inventory!.AddItemAsync(20, ticket).ConfigureAwait(false);
        await new EnterMiniGameAction().TryEnterMiniGameAsync(attacker, type, 1, 255).ConfigureAwait(false);
        var miniGame = attacker.CurrentMiniGame!;
        target.CurrentMiniGame = miniGame;
        var health = target.Attributes![Stats.CurrentHealth];

        var hit = await target.AttackByAsync(attacker, null, false).ConfigureAwait(false);

        Assert.That(hit, Is.Null);
        Assert.That(target.Attributes[Stats.CurrentHealth], Is.EqualTo(health));
        Assert.That(target.IsAttackBlockedByEvent(attacker), Is.True);
        Assert.That(attacker.IsAttackBlockedByEvent(target), Is.True);
        Assert.That(attacker.IsAttackBlockedByEvent(attacker), Is.False);

        target.CurrentMiniGame = null;
        await miniGame.DisposeAsync().ConfigureAwait(false);
    }

    private static void CreateEvent(MUnique.OpenMU.Persistence.IContext context, GameConfiguration configuration, MiniGameType type)
    {
        var map = context.CreateNew<GameMapDefinition>();
        map.Number = 1;
        map.TerrainData = new byte[ushort.MaxValue + 3];
        configuration.Maps.Add(map);
        var entrance = context.CreateNew<ExitGate>();
        entrance.Map = map;
        var definition = context.CreateNew<MiniGameDefinition>();
        definition.Type = type;
        definition.GameLevel = 1;
        definition.Entrance = entrance;
        definition.MinimumCharacterLevel = 100;
        definition.MaximumCharacterLevel = 400;
        definition.MaximumPlayerCount = 2;
        definition.TicketItem = context.CreateNew<ItemDefinition>();
        definition.TicketItem.Group = type == MiniGameType.BloodCastle ? (byte)13 : (byte)14;
        definition.TicketItem.Number = type == MiniGameType.BloodCastle ? (short)18 : (short)19;
        definition.TicketItemLevel = 1;
        configuration.MiniGameDefinitions.Add(definition);
    }
}
