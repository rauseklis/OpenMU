// <copyright file="BattlegroundChatCommands.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlayerActions.PlayerStore;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The game master command "/start [1|5|10|20]", which starts a battleground with the signed up players.
/// </summary>
[PlugIn]
[Display(Name = nameof(StartBattlegroundChatCommandPlugIn), Description = "Starts the Altar of Spirits battleground.")]
[Guid("5B0B7F3A-1E0D-4C8B-9A57-0D9B1C3E6A33")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StartBattlegroundChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/start";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var gameContext = player.GameContext;
        if (gameContext is not IGameServerContext { Id: 0 })
        {
            await player.ShowBlueMessageAsync("The battleground is not available on this server.").ConfigureAwait(false);
            return;
        }

        var argument = command.Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault() ?? "1";
        AltarOfSpiritsFormat? format = argument switch
        {
            "1" => AltarOfSpiritsFormat.OneVsOne,
            "5" => AltarOfSpiritsFormat.FiveVsFive,
            "10" => AltarOfSpiritsFormat.TenVsTen,
            "20" => AltarOfSpiritsFormat.TwentyVsTwenty,
            _ => null,
        };
        var arena = gameContext.Configuration.Maps.FirstOrDefault(m => m.Number == BattlegroundDefinition.ArenaMapNumber);
        if (format is null || arena is null)
        {
            await player.ShowBlueMessageAsync("Usage: /start 1, 5, 10 or 20 (players per team).").ConfigureAwait(false);
            return;
        }

        var signup = BattlegroundSignup.Of(gameContext);
        if (signup.CurrentMatch is { IsDisposed: false, IsDisposing: false })
        {
            await player.ShowBlueMessageAsync("A battleground is already running.").ConfigureAwait(false);
            return;
        }

        if (signup.IsOpen)
        {
            await player.ShowBlueMessageAsync("The sign-up is already open.").ConfigureAwait(false);
            return;
        }

        // Others get some time to sign up at the NPC before the match is put together.
        signup.IsOpen = true;
        var window = BattlegroundDefinition.SignupWindow;
        await player.ShowBlueMessageAsync($"Altar of Spirits sign-up is open for {window.TotalSeconds:0} seconds (NPC in Devias).").ConfigureAwait(false);
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(window).ConfigureAwait(false);
                await StartMatchAsync(player, gameContext, signup, format, arena).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                player.Logger.LogError(ex, "Error starting the battleground.");
            }
            finally
            {
                signup.IsOpen = false;
            }
        });
    }

    private static async ValueTask StartMatchAsync(Player player, IGameContext gameContext, BattlegroundSignup signup, AltarOfSpiritsFormat format, GameMapDefinition arena)
    {
        var players = signup.Take(format.TeamSize * 2);
        if (players.Count < 2)
        {
            foreach (var signed in players)
            {
                signup.Toggle(signed);
            }

            await player.ShowBlueMessageAsync("At least 2 players have to sign up at the NPC in Devias.").ConfigureAwait(false);
            return;
        }

        var definition = new BattlegroundDefinition(arena, format);
        if (await gameContext.MiniGames.GetOrCreateAsync(definition, player).ConfigureAwait(false) is not BattlegroundContext match)
        {
            await player.ShowBlueMessageAsync("The battleground could not be created.").ConfigureAwait(false);
            return;
        }

        signup.CurrentMatch = match;
        foreach (var participant in players)
        {
            if (await match.TryEnterAsync(participant).ConfigureAwait(false) != PlayerActions.MiniGames.EnterResult.Success)
            {
                continue;
            }

            if (participant.Party is { } party)
            {
                await party.KickMySelfAsync(participant).ConfigureAwait(false);
            }

            await participant.MagicEffectList.ClearEffectsAfterDeathAsync().ConfigureAwait(false);
            if (participant.ShopStorage?.StoreOpen ?? false)
            {
                await new CloseStoreAction().CloseStoreAsync(participant).ConfigureAwait(false);
            }

            await participant.WarpToAsync(definition.Entrance!).ConfigureAwait(false);
        }

        // No need to wait the whole entering time, everybody is already there.
        match.SkipCurrentWait();
        await player.ShowBlueMessageAsync($"Battleground started with {players.Count} players. It begins in 30 seconds.").ConfigureAwait(false);
    }
}

/// <summary>
/// The game master command "/stop", which ends the running battleground.
/// </summary>
[PlugIn]
[Display(Name = nameof(StopBattlegroundChatCommandPlugIn), Description = "Stops the Altar of Spirits battleground.")]
[Guid("A8F2C6D4-7B19-4E63-8F05-3C4D2B1E9A44")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StopBattlegroundChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stop";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (BattlegroundSignup.Of(player.GameContext).CurrentMatch is not { IsDisposed: false, IsDisposing: false } match)
        {
            await player.ShowBlueMessageAsync("No battleground is running.").ConfigureAwait(false);
            return;
        }

        match.Stop();
        await player.ShowBlueMessageAsync("The battleground is being stopped.").ConfigureAwait(false);
    }
}
