// <copyright file="StopSeaWormInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master end the Sea Worm invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Stop Sea Worm Invasion Chat Command", Description = "Handles the GM command /stopseaworm, which ends the Sea Worm invasion immediately on this game server. The remaining Sea Worms disappear.")]
[Guid("D280B9D2-4F60-46F6-84F9-A1F57E2BC4B6")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopSeaWormInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stopseaworm";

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

        if (!invasion.StopByGameMaster(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Sea Worm invasion is not running.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync("The Sea Worm invasion is ending now.").ConfigureAwait(false);
    }
}
