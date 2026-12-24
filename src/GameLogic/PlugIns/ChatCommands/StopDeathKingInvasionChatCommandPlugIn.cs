// <copyright file="StopDeathKingInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master end the Death King invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Stop Death King Invasion Chat Command", Description = "Handles the GM command /stopdeathking, which ends the Death King invasion immediately on this game server. The remaining Death Kings disappear.")]
[Guid("7BAFF990-2F46-4A88-8E3F-56AA082911CF")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopDeathKingInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stopdeathking";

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

        if (!invasion.StopByGameMaster(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Death King invasion is not running.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync("The Death King invasion is ending now.").ConfigureAwait(false);
    }
}
