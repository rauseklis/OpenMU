// <copyright file="StartDoppelgangerChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlayerActions.MiniGames;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master bring a player and their party into the Doppelganger event,
/// without a ticket: <c>/startdoppel name</c>.
/// </summary>
[PlugIn]
[Display(Name = "Start Doppelganger Chat Command", Description = "Handles the GM command /startdoppel name, which lets the player and their party enter the Doppelganger without a ticket.")]
[Guid("A3F61C08-9E27-4D5B-8C14-7B2E0D9F5A66")]
[ChatCommandHelp(Command, typeof(TraceChatCommandArgs), CharacterStatus.GameMaster)]
public class StartDoppelgangerChatCommandPlugIn : EnterEventWithoutTicketChatCommandPlugInBase
{
    private const string Command = "/startdoppel";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override string EventName => "Doppelganger";

    /// <inheritdoc />
    protected override ValueTask<bool> EnterAsync(Player player) => new EnterDoppelgangerAction().EnterWithoutTicketAsync(player);
}
