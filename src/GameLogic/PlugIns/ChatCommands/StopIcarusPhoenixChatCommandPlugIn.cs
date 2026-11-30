// <copyright file="StopIcarusPhoenixChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master end the Icarus Phoenix invasion right away, on the game server where it is typed.
/// Nobody gets a feather.
/// </summary>
[PlugIn]
[Display(Name = "Stop Icarus Phoenix Invasion Chat Command", Description = "Handles the GM command /stopphoenix, which ends the Icarus Phoenix invasion immediately on this game server. Nobody gets a feather.")]
[Guid("48E35DD1-ADD1-48CD-A83D-EBF1AD57CC91")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopIcarusPhoenixChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stopphoenix";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var invasion = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<IcarusPhoenixInvasionPlugIn>()
            .FirstOrDefault();
        if (invasion is null)
        {
            await player.ShowBlueMessageAsync("The Icarus Phoenix invasion is not active.").ConfigureAwait(false);
            return;
        }

        if (!invasion.StopByGameMaster(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Icarus Phoenix invasion is not running.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync("The Icarus Phoenix invasion is ending now. Nobody gets a feather.").ConfigureAwait(false);
    }
}
