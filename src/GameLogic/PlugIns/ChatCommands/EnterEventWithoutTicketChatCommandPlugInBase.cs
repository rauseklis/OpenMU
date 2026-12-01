// <copyright file="EnterEventWithoutTicketChatCommandPlugInBase.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;

/// <summary>
/// The base of the game master commands which let a player and the members of their party
/// enter an event without a ticket, e.g. <c>/startig name</c>.
/// </summary>
public abstract class EnterEventWithoutTicketChatCommandPlugInBase : ChatCommandPlugInBase<TraceChatCommandArgs>
{
    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <summary>
    /// Gets the name of the event, which is shown in the messages.
    /// </summary>
    protected abstract string EventName { get; }

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player gameMaster, TraceChatCommandArgs arguments)
    {
        var player = await this.GetPlayerByCharacterNameAsync(gameMaster, arguments.CharacterName ?? string.Empty).ConfigureAwait(false);
        if (player is null)
        {
            return;
        }

        // The named player enters first, so that the others join their game.
        var players = new List<Player> { player };
        if (player.Party is { } party)
        {
            players.AddRange(party.PartyList.OfType<Player>().Where(member => member != player && member.GameContext == player.GameContext));
        }

        var entered = new List<string>();
        foreach (var member in players)
        {
            if (member.CurrentMiniGame is null && await this.EnterAsync(member).ConfigureAwait(false))
            {
                entered.Add(member.Name);
                await member.ShowBlueMessageAsync($"A game master let you into the {this.EventName}.").ConfigureAwait(false);
            }
        }

        if (entered.Count == 0)
        {
            await gameMaster.ShowBlueMessageAsync($"Nobody could enter the {this.EventName} (already in an event, wrong level or no free game).").ConfigureAwait(false);
            return;
        }

        await gameMaster.ShowBlueMessageAsync($"{entered.Count} of {players.Count} entered the {this.EventName}: {string.Join(", ", entered)}.").ConfigureAwait(false);
    }

    /// <summary>
    /// Lets the player enter the event without a ticket.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player entered the event.</returns>
    protected abstract ValueTask<bool> EnterAsync(Player player);
}
