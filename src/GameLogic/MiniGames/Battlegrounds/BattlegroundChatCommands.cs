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
/// Base of the game master commands "/start1v1", "/start5v5", "/start10v10" and "/start20v20", which start
/// a battleground with the signed up players. They have their own names, because other events have start commands too.
/// </summary>
public abstract class StartBattlegroundChatCommandPlugInBase : IChatCommandPlugIn
{
    /// <inheritdoc />
    public abstract string Key { get; }

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <summary>
    /// Gets the format of the match which this command starts.
    /// </summary>
    protected abstract AltarOfSpiritsFormat Format { get; }

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var gameContext = player.GameContext;
        if (gameContext is not IGameServerContext { Id: 0 })
        {
            await player.ShowBlueMessageAsync("The battleground is not available on this server.").ConfigureAwait(false);
            return;
        }

        var format = this.Format;
        var arena = gameContext.Configuration.Maps.FirstOrDefault(m => m.Number == BattlegroundDefinition.ArenaMapNumber);
        if (arena is null)
        {
            await player.ShowBlueMessageAsync("The arena map was not found.").ConfigureAwait(false);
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

        await player.ShowBlueMessageAsync($"Battleground started with {entered.Count} players. It begins in 30 seconds.").ConfigureAwait(false);
    }
}

/// <summary>
/// The game master command "/start1v1".
/// </summary>
[PlugIn]
[Display(Name = nameof(StartBattleground1Vs1ChatCommandPlugIn), Description = "Starts the Altar of Spirits battleground 1v1.")]
[Guid("5B0B7F3A-1E0D-4C8B-9A57-0D9B1C3E6A33")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StartBattleground1Vs1ChatCommandPlugIn : StartBattlegroundChatCommandPlugInBase
{
    private const string Command = "/start1v1";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.OneVsOne;
}

/// <summary>
/// The game master command "/start5v5".
/// </summary>
[PlugIn]
[Display(Name = nameof(StartBattleground5Vs5ChatCommandPlugIn), Description = "Starts the Altar of Spirits battleground 5v5.")]
[Guid("C4D81E27-6A93-4B5F-8E10-2F7A9B3D5C61")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StartBattleground5Vs5ChatCommandPlugIn : StartBattlegroundChatCommandPlugInBase
{
    private const string Command = "/start5v5";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.FiveVsFive;
}

/// <summary>
/// The game master command "/start10v10".
/// </summary>
[PlugIn]
[Display(Name = nameof(StartBattleground10Vs10ChatCommandPlugIn), Description = "Starts the Altar of Spirits battleground 10v10.")]
[Guid("E92B4A6D-3C75-4F18-A0D2-8B1E6C4F7A92")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StartBattleground10Vs10ChatCommandPlugIn : StartBattlegroundChatCommandPlugInBase
{
    private const string Command = "/start10v10";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.TenVsTen;
}

/// <summary>
/// The game master command "/start20v20".
/// </summary>
[PlugIn]
[Display(Name = nameof(StartBattleground20Vs20ChatCommandPlugIn), Description = "Starts the Altar of Spirits battleground 20v20.")]
[Guid("1F6C8E3A-9D42-4B07-B5A8-4E2D7F9C0B13")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StartBattleground20Vs20ChatCommandPlugIn : StartBattlegroundChatCommandPlugInBase
{
    private const string Command = "/start20v20";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.TwentyVsTwenty;
}

/// <summary>
/// Base of the game master commands "/stop1v1", "/stop5v5", "/stop10v10" and "/stop20v20", which end the
/// running battleground of that format.
/// </summary>
public abstract class StopBattlegroundChatCommandPlugInBase : IChatCommandPlugIn
{
    /// <inheritdoc />
    public abstract string Key { get; }

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <summary>
    /// Gets the format of the match which this command stops.
    /// </summary>
    protected abstract AltarOfSpiritsFormat Format { get; }

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        if (BattlegroundSignup.Of(player.GameContext).CurrentMatch is not { IsDisposed: false, IsDisposing: false } match
            || match.Match.Format != this.Format)
        {
            await player.ShowBlueMessageAsync($"No {this.Key[5..]} battleground is running.").ConfigureAwait(false);
            return;
        }

        match.Stop();
        await player.ShowBlueMessageAsync("The battleground is being stopped.").ConfigureAwait(false);
    }
}

/// <summary>
/// The game master command "/stop1v1".
/// </summary>
[PlugIn]
[Display(Name = nameof(StopBattleground1Vs1ChatCommandPlugIn), Description = "Stops the Altar of Spirits battleground 1v1.")]
[Guid("A8F2C6D4-7B19-4E63-8F05-3C4D2B1E9A44")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StopBattleground1Vs1ChatCommandPlugIn : StopBattlegroundChatCommandPlugInBase
{
    private const string Command = "/stop1v1";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.OneVsOne;
}

/// <summary>
/// The game master command "/stop5v5".
/// </summary>
[PlugIn]
[Display(Name = nameof(StopBattleground5Vs5ChatCommandPlugIn), Description = "Stops the Altar of Spirits battleground 5v5.")]
[Guid("3D7E9A15-B2C4-4F68-9E01-5A8C6B2D4F73")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StopBattleground5Vs5ChatCommandPlugIn : StopBattlegroundChatCommandPlugInBase
{
    private const string Command = "/stop5v5";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.FiveVsFive;
}

/// <summary>
/// The game master command "/stop10v10".
/// </summary>
[PlugIn]
[Display(Name = nameof(StopBattleground10Vs10ChatCommandPlugIn), Description = "Stops the Altar of Spirits battleground 10v10.")]
[Guid("7A1C5E93-D8B6-4A24-8F37-9C0E2B4D6A85")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StopBattleground10Vs10ChatCommandPlugIn : StopBattlegroundChatCommandPlugInBase
{
    private const string Command = "/stop10v10";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.TenVsTen;
}

/// <summary>
/// The game master command "/stop20v20".
/// </summary>
[PlugIn]
[Display(Name = nameof(StopBattleground20Vs20ChatCommandPlugIn), Description = "Stops the Altar of Spirits battleground 20v20.")]
[Guid("B5E3D7F1-2A98-4C60-A1B4-6D8F0C2E4A97")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public sealed class StopBattleground20Vs20ChatCommandPlugIn : StopBattlegroundChatCommandPlugInBase
{
    private const string Command = "/stop20v20";

    /// <inheritdoc />
    public override string Key => Command;

    /// <inheritdoc />
    protected override AltarOfSpiritsFormat Format => AltarOfSpiritsFormat.TwentyVsTwenty;
}
