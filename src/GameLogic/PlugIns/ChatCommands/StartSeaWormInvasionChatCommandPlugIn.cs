// <copyright file="StartSeaWormInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master start the Sea Worm invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Start Sea Worm Invasion Chat Command", Description = "Handles the GM command /startseaworm, which starts the Sea Worm invasion in Atlans immediately on this game server.")]
[Guid("FEF5D554-E6F1-4823-94F1-D60E8BB72B41")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartSeaWormInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startseaworm";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var invasion = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<SeaWormInvasionPlugIn>()
            .FirstOrDefault();
        if (invasion is null)
        {
            await player.ShowBlueMessageAsync("The Sea Worm invasion is not active.").ConfigureAwait(false);
            return;
        }

        if (!invasion.IsEnabledOn(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Sea Worm invasion is not enabled on this server.").ConfigureAwait(false);
            return;
        }

        if (invasion.IsRunning(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Sea Worm invasion is already running.").ConfigureAwait(false);
            return;
        }

        invasion.StartByGameMaster(player.GameContext);
        await player.ShowBlueMessageAsync("The Sea Worm invasion is starting now.").ConfigureAwait(false);
    }
}
