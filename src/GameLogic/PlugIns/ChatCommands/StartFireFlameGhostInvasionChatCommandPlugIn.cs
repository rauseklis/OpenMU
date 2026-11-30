// <copyright file="StartFireFlameGhostInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master start the Fire Flame Ghost invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Start Fire Flame Ghost Invasion Chat Command", Description = "Handles the GM command /startghost, which starts the Fire Flame Ghost invasion on Kanturu Ruins and Aida immediately on this game server.")]
[Guid("72BADA1F-C356-4BF6-BC98-34EC9E39C459")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartFireFlameGhostInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startghost";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var invasion = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<FireFlameGhostInvasionPlugIn>()
            .FirstOrDefault();
        if (invasion is null)
        {
            await player.ShowBlueMessageAsync("The Fire Flame Ghost invasion is not active.").ConfigureAwait(false);
            return;
        }

        if (!invasion.IsEnabledOn(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Fire Flame Ghost invasion is not enabled on this server.").ConfigureAwait(false);
            return;
        }

        if (invasion.IsRunning(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Fire Flame Ghost invasion is already running.").ConfigureAwait(false);
            return;
        }

        invasion.StartByGameMaster(player.GameContext);
        await player.ShowBlueMessageAsync("The Fire Flame Ghost invasion is starting now.").ConfigureAwait(false);
    }
}
