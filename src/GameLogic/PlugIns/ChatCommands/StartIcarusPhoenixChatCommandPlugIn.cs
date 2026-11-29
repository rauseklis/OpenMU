// <copyright file="StartIcarusPhoenixChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master start the Icarus Phoenix invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Start Icarus Phoenix Invasion Chat Command", Description = "Handles the GM command /startphoenix, which starts the Icarus Phoenix invasion immediately on this game server.")]
[Guid("A3DFA75E-82F0-4EDF-94FF-F76A5CF08F37")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartIcarusPhoenixChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startphoenix";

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

        if (!invasion.IsEnabledOn(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Icarus Phoenix invasion is not enabled on this server.").ConfigureAwait(false);
            return;
        }

        if (invasion.IsRunning(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Icarus Phoenix invasion is already running.").ConfigureAwait(false);
            return;
        }

        if (await player.GameContext.GetMapAsync((invasion.Configuration ?? IcarusPhoenixInvasionConfiguration.Default).MapId).ConfigureAwait(false) is null)
        {
            await player.ShowBlueMessageAsync("Icarus is not available on this server.").ConfigureAwait(false);
            return;
        }

        invasion.StartByGameMaster(player.GameContext);
        await player.ShowBlueMessageAsync("The Icarus Phoenix invasion is starting now.").ConfigureAwait(false);
    }
}
