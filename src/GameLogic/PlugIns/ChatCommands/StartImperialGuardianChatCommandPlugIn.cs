// <copyright file="StartImperialGuardianChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.PlayerActions.MiniGames;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master bring a player and their party into the Imperial Guardian event
/// of the current day, without a ticket and without the daily entry limit: <c>/startig name</c>.
/// </summary>
[PlugIn]
[Display(Name = "Start Imperial Guardian Chat Command", Description = "Handles the GM command /startig name, which lets the player and their party enter the Imperial Guardian without a ticket.")]
[Guid("5D8B3F27-1C64-4A9E-B07D-2E9F6A4C8B13")]
[ChatCommandHelp(Command, typeof(TraceChatCommandArgs), CharacterStatus.GameMaster)]
public class StartImperialGuardianChatCommandPlugIn : EnterEventWithoutTicketChatCommandPlugInBase
{
    private const string Command = "/startig";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override string EventName => "Imperial Guardian";

    /// <inheritdoc />
    protected override ValueTask<bool> EnterAsync(Player player) => new EnterImperialGuardianAction().EnterWithoutTicketAsync(player);
}
