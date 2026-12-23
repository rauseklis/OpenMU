// <copyright file="StopWhiteRabbitInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master end the White Rabbit invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Stop White Rabbit Invasion Chat Command", Description = "Handles the GM command /stoprabbit, which ends the White Rabbit invasion immediately on this game server. The remaining White Rabbits disappear.")]
[Guid("4EE2395E-815D-4C25-9568-D9DDE297F3A0")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopWhiteRabbitInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stoprabbit";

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

        if (!invasion.StopByGameMaster(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The White Rabbit invasion is not running.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync("The White Rabbit invasion is ending now.").ConfigureAwait(false);
    }
}
