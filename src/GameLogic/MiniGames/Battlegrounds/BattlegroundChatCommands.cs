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
/// The game master command "/startpvp", which starts the Altar of Spirits PvP event with the signed up players.
/// It has its own name, because other events have start commands too.
/// </summary>
[PlugIn]
[Display(Name = nameof(StartBattlegroundChatCommandPlugIn), Description = "Starts the Arena PvP event.")]
[Guid("5B0B7F3A-1E0D-4C8B-9A57-0D9B1C3E6A33")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StartBattlegroundChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/startpvp";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var message = await BattlegroundStarter.TryOpenSignupAsync(player.GameContext, player.Logger).ConfigureAwait(false);
        if (message is not null)
        {
            await player.ShowBlueMessageAsync(message).ConfigureAwait(false);
        }
    }
}

/// <summary>
/// Opens the sign-up of the battleground and starts the match, for the game master command and the schedule.
/// </summary>
internal static class BattlegroundStarter
{
    /// <summary>
    /// Opens the sign-up, if the event can run on this game server and none is open or running.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <param name="logger">The logger.</param>
    /// <returns>The reason why the sign-up was not opened; <c>null</c>, if it was opened.</returns>
    public static async ValueTask<string?> TryOpenSignupAsync(IGameContext gameContext, ILogger logger)
    {
        if (gameContext is not IGameServerContext { Id: 0 })
        {
            return "The battleground is not available on this server.";
        }

        var format = AltarOfSpiritsFormat.Standard;
        var arena = gameContext.Configuration.Maps.FirstOrDefault(m => m.Number == BattlegroundDefinition.ArenaMapNumber);
        if (arena is null)
        {
            return "The arena map was not found.";
        }

        var signup = BattlegroundSignup.Of(gameContext);
        if (signup.CurrentMatch is { IsDisposed: false, IsDisposing: false })
        {
            return "A battleground is already running.";
        }

        if (signup.IsOpen)
        {
            return "The sign-up is already open.";
        }

        // Others get some time to sign up at the NPC before the match is put together.
        signup.IsOpen = true;
        var window = BattlegroundDefinition.SignupWindow;
        await gameContext.SendGlobalNotificationAsync($"[Arena] PvP event: sign-up is open for {window.TotalSeconds:0} seconds. Click Little Santa in Devias (218, 51) to take part!").ConfigureAwait(false);
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(window / 2).ConfigureAwait(false);
                await gameContext.SendGlobalNotificationAsync($"[Arena] PvP event: {window.TotalSeconds / 2:0} seconds left to sign up in Devias.").ConfigureAwait(false);
                await Task.Delay(window - (window / 2)).ConfigureAwait(false);
                await StartMatchAsync(gameContext, signup, format, arena, logger).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error starting the battleground.");
            }
            finally
            {
                signup.IsOpen = false;
            }
        });

        return null;
    }

    private static async ValueTask StartMatchAsync(IGameContext gameContext, BattlegroundSignup signup, AltarOfSpiritsFormat format, GameMapDefinition arena, ILogger logger)
    {
        var players = signup.Take(format.TeamSize * 2);
        if (players.Count < 2)
        {
            foreach (var signed in players)
            {
                signup.Toggle(signed);
            }

            await gameContext.SendGlobalNotificationAsync("[Arena] PvP event was cancelled: at least 2 players have to sign up.").ConfigureAwait(false);
            return;
        }

        var definition = new BattlegroundDefinition(arena, format);
        if (await gameContext.MiniGames.GetOrCreateAsync(definition, players.First()).ConfigureAwait(false) is not BattlegroundContext match)
        {
            logger.LogError("The battleground could not be created.");
            return;
        }

        signup.CurrentMatch = match;
        var entered = new List<Player>();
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

            entered.Add(participant);
            await participant.WarpToAsync(definition.Entrance!).ConfigureAwait(false);
        }

        // A warping player counts as not alive until his client has loaded the map, so skipping the
        // entering time at once would count nobody. Wait for the arrival (at most 20 seconds) first.
        for (var i = 0; i < 80 && entered.Any(p => !p.IsAlive && p.PlayerState.CurrentState != PlayerState.Disconnected); i++)
        {
            await Task.Delay(250).ConfigureAwait(false);
        }

        if (entered.All(p => p.IsAlive))
        {
            // No need to wait the whole entering time, everybody is already there.
            match.SkipCurrentWait();
        }

        await gameContext.SendGlobalNotificationAsync($"[Arena] PvP event started with {entered.Count} players. It begins in 30 seconds.").ConfigureAwait(false);
    }
}

/// <summary>
/// The game master command "/stoppvp", which ends the running Altar of Spirits PvP event.
/// </summary>
[PlugIn]
[Display(Name = nameof(StopBattlegroundChatCommandPlugIn), Description = "Stops the Arena PvP event.")]
[Guid("A8F2C6D4-7B19-4E63-8F05-3C4D2B1E9A44")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StopBattlegroundChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/stoppvp";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (BattlegroundSignup.Of(player.GameContext).CurrentMatch is not { IsDisposed: false, IsDisposing: false } match)
        {
            await player.ShowBlueMessageAsync("No PvP event is running.").ConfigureAwait(false);
            return;
        }

        match.Stop();
        await player.ShowBlueMessageAsync("The PvP event is being stopped.").ConfigureAwait(false);
    }
}
