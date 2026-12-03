// <copyright file="CastleSiegeChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.CastleSiege;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// A chat command for game masters to control the Castle Siege of the game server they are on:
/// <c>/cs</c> or <c>/cs info</c> shows the state, <c>/cs next</c> goes to the next state, <c>/cs state Start</c> goes to a state,
/// <c>/cs stop</c> ends the running battle now, <c>/cs owner GuildName</c> gives the castle to a guild and
/// <c>/cs reset</c> stops everything at any time and starts a new cycle with the guild registration.
/// Every game server has its own castle, so the command only changes the castle of the current server.
/// </summary>
[PlugIn]
[Display(Name = "Castle Siege Chat Command", Description = "Handles the GM command /cs (info, next, state <name>, stop, reset, owner <guild>) for the Castle Siege of the current game server.")]
[Guid("6F3B9A12-84D5-4C7E-B1A0-2E9D5C8F7A31")]
[ChatCommandHelp(Command, CharacterStatus.GameMaster)]
public class CastleSiegeChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/cs";

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.GameMaster;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var plugIn = player.GameContext.PlugInManager
            .GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<CastleSiegePlugIn>()
            .FirstOrDefault();
        if (plugIn?.GetContext(player.GameContext) is not { IsInitialized: true } context)
        {
            await player.ShowBlueMessageAsync("Castle Siege is not active on this server.").ConfigureAwait(false);
            return;
        }

        var administration = new CastleSiegeAdministration(plugIn);
        var arguments = command.Length > Command.Length
            ? command[Command.Length..].Trim()
            : string.Empty;
        var separator = arguments.IndexOf(' ');
        var action = (separator < 0 ? arguments : arguments[..separator]).ToLowerInvariant();
        var value = separator < 0 ? string.Empty : arguments[(separator + 1)..].Trim();

        switch (action)
        {
            case "":
            case "info":
                await ShowInfoAsync(player, administration, context).ConfigureAwait(false);
                break;
            case "next":
                await ForceStateAsync(player, administration, context.Schedule.GetNextState(context.CurrentState)).ConfigureAwait(false);
                break;
            case "state":
                if (!TryParseState(value, out var state))
                {
                    await player.ShowBlueMessageAsync($"Unknown state '{value}'. Use: {string.Join(", ", Enum.GetNames<CastleSiegeState>())}.").ConfigureAwait(false);
                    return;
                }

                await ForceStateAsync(player, administration, state).ConfigureAwait(false);
                break;
            case "owner":
                var ownerResult = await administration.SetOwnerAsync(player.GameContext, value).ConfigureAwait(false);
                await player.ShowBlueMessageAsync(ownerResult.IsSuccess
                    ? $"The castle of this server now belongs to the guild {value}."
                    : $"The owner was not changed: {ownerResult.Error}.").ConfigureAwait(false);
                break;
            case "stop":
                // Ends the battle now, like at its scheduled end: the result counts and the cycle continues by itself.
                if (context.CurrentState is not (CastleSiegeState.Ready or CastleSiegeState.Start))
                {
                    await player.ShowBlueMessageAsync($"No battle is running ({context.CurrentState}). Use /cs reset to start a new cycle.").ConfigureAwait(false);
                    return;
                }

                await ForceStateAsync(player, administration, CastleSiegeState.End).ConfigureAwait(false);
                break;
            case "reset":
                // Works at any time, also during the battle: the end of the cycle removes the gates, statues, machines,
                // life stones, sides and registrations, then a new guild registration starts at once. The owner stays.
                var resetResult = administration.ForceState(player.GameContext, CastleSiegeState.EndCycle);
                await player.ShowBlueMessageAsync(resetResult.IsSuccess
                    ? "Castle Siege of this server starts again within a few seconds: registrations are removed and a new guild registration starts."
                    : $"The cycle was not reset: {resetResult.Error}.").ConfigureAwait(false);
                break;
            default:
                await player.ShowBlueMessageAsync("Use: /cs info, /cs next, /cs state <name>, /cs stop, /cs reset, /cs owner <guild>").ConfigureAwait(false);
                break;
        }
    }

    private static bool TryParseState(string value, out CastleSiegeState state)
    {
        if (byte.TryParse(value, out var number) && Enum.IsDefined((CastleSiegeState)number))
        {
            state = (CastleSiegeState)number;
            return true;
        }

        return Enum.TryParse(value, true, out state) && Enum.IsDefined(state);
    }

    private static async ValueTask ForceStateAsync(Player player, CastleSiegeAdministration administration, CastleSiegeState state)
    {
        var result = administration.ForceState(player.GameContext, state);
        await player.ShowBlueMessageAsync(result.IsSuccess
            ? $"Castle Siege goes to the state {state} within a few seconds."
            : $"The state was not changed: {result.Error}.").ConfigureAwait(false);
    }

    private static async ValueTask ShowInfoAsync(Player player, CastleSiegeAdministration administration, CastleSiegeContext context)
    {
        var snapshot = await administration.GetSnapshotAsync(player.GameContext).ConfigureAwait(false);
        if (snapshot is null)
        {
            await player.ShowBlueMessageAsync("Castle Siege is not ready yet on this server.").ConfigureAwait(false);
            return;
        }

        await player.ShowBlueMessageAsync($"Castle Siege server {context.GameServerId}: {snapshot.State} until {snapshot.StateEndTimeUtc:ddd HH:mm} UTC.").ConfigureAwait(false);
        await player.ShowBlueMessageAsync($"Owner: {snapshot.OwnerGuildName ?? "none"}. Registered guilds: {snapshot.Registrations.Count}.").ConfigureAwait(false);
        await player.ShowBlueMessageAsync($"Min. guild members: {context.RegisterMinMembers}. Crown without switches: {(context.CrownWithoutSwitches ? "on" : "off")}.").ConfigureAwait(false);
    }
}
