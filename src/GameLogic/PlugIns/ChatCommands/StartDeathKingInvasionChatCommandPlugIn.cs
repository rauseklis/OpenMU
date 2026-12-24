// <copyright file="StartDeathKingInvasionChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master start the Death King invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Start Death King Invasion Chat Command", Description = "Handles the GM command /startdeathking, which starts the Death King invasion in Dungeon immediately on this game server.")]
[Guid("985E04D7-346D-484C-8CDA-3D8516ECA361")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartDeathKingInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startdeathking";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var invasion = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<DeathKingInvasionPlugIn>()
            .FirstOrDefault();
        if (invasion is null)
        {
            await player.ShowBlueMessageAsync("The Death King invasion is not active.").ConfigureAwait(false);
            return;
        }

        if (!invasion.IsEnabledOn(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Death King invasion is not enabled on this server.").ConfigureAwait(false);
            return;
        }

        if (invasion.IsRunning(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Death King invasion is already running.").ConfigureAwait(false);
            return;
        }

        invasion.StartByGameMaster(player.GameContext);
        await player.ShowBlueMessageAsync("The Death King invasion is starting now.").ConfigureAwait(false);
    }
}
