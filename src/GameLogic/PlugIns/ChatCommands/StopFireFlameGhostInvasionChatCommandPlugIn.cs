// <copyright file="StopFireFlameGhostInvasionChatCommandPlugIn.cs" company="MUnique">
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
/// A chat command which lets a game master end the Fire Flame Ghost invasion right away, on the game server where it is typed.
/// </summary>
[PlugIn]
[Display(Name = "Stop Fire Flame Ghost Invasion Chat Command", Description = "Handles the GM command /stopghost, which ends the Fire Flame Ghost invasion immediately on this game server. The remaining monsters disappear.")]
[Guid("40234794-0532-45F1-9707-B5B2E6A7BCA8")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopFireFlameGhostInvasionChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stopghost";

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

        if (!invasion.StopByGameMaster(player.GameContext))
        {
            await player.ShowBlueMessageAsync("The Fire Flame Ghost invasion is not running.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync("The Fire Flame Ghost invasion is ending now.").ConfigureAwait(false);
    }
}
