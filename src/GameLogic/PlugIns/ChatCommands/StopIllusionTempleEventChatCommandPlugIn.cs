// <copyright file="StopIllusionTempleEventChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command which lets a game master end all running illusion temples of the game server where it is typed.
/// A temple ends as if the time was up: the leading team wins, if it has at least 2 points.
/// </summary>
[PlugIn]
[Display(Name = "Stop Illusion Temple Chat Command", Description = "Handles the GM command /stopit, which ends all running illusion temples on this game server, as if the time was up.")]
[Guid("C4E81A27-6D3F-4B95-8A12-E7F05B9C3D64")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class StopIllusionTempleEventChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stopit";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var temples = player.GameContext.MiniGames.GetRunningMiniGames(MiniGameType.IllusionTemple)
            .OfType<IllusionTempleContext>()
            .ToList();
        if (temples.Count == 0)
        {
            await player.ShowBlueMessageAsync("No illusion temple is running.").ConfigureAwait(false);
            return;
        }

        foreach (var temple in temples)
        {
            temple.StopByGameMaster();
        }

        await player.ShowBlueMessageAsync($"Illusion Temple: {temples.Count} temple(s) are ending now.").ConfigureAwait(false);
    }
}
