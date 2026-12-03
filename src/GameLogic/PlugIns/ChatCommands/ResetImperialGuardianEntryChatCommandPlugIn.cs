// <copyright file="ResetImperialGuardianEntryChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands.Arguments;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master allow an online player another entry into the Imperial Guardian
/// event today, despite the daily entry limit: <c>/igreset name</c>.
/// </summary>
[PlugIn]
[Display(Name = "Reset Imperial Guardian Entry Chat Command", Description = "Handles the GM command /igreset name, which allows the player another Imperial Guardian entry today.")]
[Guid("E71B4D92-6A3C-4F08-9D25-1C8E7B3A5F40")]
[ChatCommandHelp(Command, typeof(TraceChatCommandArgs), CharacterStatus.GameMaster)]
public class ResetImperialGuardianEntryChatCommandPlugIn : ChatCommandPlugInBase<TraceChatCommandArgs>
{
    private const string Command = "/igreset";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    public override CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    protected override async ValueTask DoHandleCommandAsync(Player gameMaster, TraceChatCommandArgs arguments)
    {
        var player = await this.GetPlayerByCharacterNameAsync(gameMaster, arguments.CharacterName ?? string.Empty).ConfigureAwait(false);
        if (player is null)
        {
            return;
        }

        if (ImperialGuardianDailyEntry.Reset(player))
        {
            await player.ShowBlueMessageAsync("A game master allowed you to enter the Imperial Guardian again today.").ConfigureAwait(false);
            await gameMaster.ShowBlueMessageAsync($"{player.Name} can enter the Imperial Guardian again today.").ConfigureAwait(false);
            return;
        }

        await gameMaster.ShowBlueMessageAsync($"{player.Name} didn't enter the Imperial Guardian today, so they can already enter.").ConfigureAwait(false);
    }
}
