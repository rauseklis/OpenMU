// <copyright file="StartWhiteRabbitInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master start the White Rabbit invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Start White Rabbit Invasion Chat Command", Description = "Handles the GM command /startrabbit, which starts the White Rabbit invasion in Lorencia, Noria and Devias immediately on this game server.")]
[Guid("76BC3F0F-EF85-46EB-8871-CF0E7A070502")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartWhiteRabbitInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startrabbit";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var invasion = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<WhiteRabbitInvasionPlugIn>()
            .FirstOrDefault();
        if (invasion is null)
        {
            await player.ShowBlueMessageAsync("The White Rabbit invasion is not active.").ConfigureAwait(false);
            return;
        }

        if (!invasion.IsEnabledOn(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The White Rabbit invasion is not enabled on this server.").ConfigureAwait(false);
            return;
        }

        if (invasion.IsRunning(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The White Rabbit invasion is already running.").ConfigureAwait(false);
            return;
        }

        invasion.StartByGameMaster(player.GameContext);
        await player.ShowBlueMessageAsync("The White Rabbit invasion is starting now.").ConfigureAwait(false);
    }
}
