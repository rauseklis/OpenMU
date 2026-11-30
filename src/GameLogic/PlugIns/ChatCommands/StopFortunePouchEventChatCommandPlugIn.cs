// <copyright file="StopFortunePouchEventChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master end the Fortune Pouch event right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Stop Fortune Pouch Event Chat Command", Description = "Handles the GM command /stoppouch, which ends the Fortune Pouch event immediately on this game server. The remaining monsters disappear.")]
[Guid("72D401BD-EC43-40DC-9A74-58E7283D6E3A")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopFortunePouchEventChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stoppouch";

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

        if (!invasion.StopByGameMaster(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Fortune Pouch event is not running.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync("The Fortune Pouch event is ending now.").ConfigureAwait(false);
    }
}
