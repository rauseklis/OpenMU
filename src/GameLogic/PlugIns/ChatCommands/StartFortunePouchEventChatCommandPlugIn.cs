// <copyright file="StartFortunePouchEventChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master start the Fortune Pouch event right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Start Fortune Pouch Event Chat Command", Description = "Handles the GM command /startpouch, which starts the Fortune Pouch event on Lost Tower and Dungeon immediately on this game server.")]
[Guid("D58B670D-8342-4DD9-9F5F-5A84BE57A74E")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StartFortunePouchEventChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startpouch";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var invasion = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<FortunePouchEventPlugIn>()
            .FirstOrDefault();
        if (invasion is null)
        {
            await player.ShowBlueMessageAsync("The Fortune Pouch event is not active.").ConfigureAwait(false);
            return;
        }

        if (!invasion.IsEnabledOn(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Fortune Pouch event is not enabled on this server.").ConfigureAwait(false);
            return;
        }

        if (invasion.IsRunning(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Fortune Pouch event is already running.").ConfigureAwait(false);
            return;
        }

        invasion.StartByGameMaster(player.GameContext);
        await player.ShowBlueMessageAsync("The Fortune Pouch event is starting now.").ConfigureAwait(false);
    }
}
