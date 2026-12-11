// <copyright file="CatchUpExperiencePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives characters further behind in the ranking (resets, then master level, then level) more experience.
/// The ranking is read every few minutes, never per kill. Master experience is not changed, and in a party
/// every member gets the bonus of its own place. It only applies to the configured game server.
/// </summary>
[PlugIn]
[Display(Name = "Catch-up experience", Description = "Multiplies the experience of a character by a bonus which grows with the distance from the top of the reset ranking, only on the configured game server (default: the 500x server).")]
[Guid("C7A3E5B1-4D29-4F86-9B10-6E2D8A7F3C54")]
public sealed class CatchUpExperiencePlugIn : IExperienceCalculationPlugIn, IPeriodicTaskPlugIn, ISupportCustomConfiguration<CatchUpExperienceConfiguration>, ISupportDefaultCustomConfiguration
{
    private const int BuffUpdateSeconds = 10;

    private readonly CatchUpRankingCache _cache = new();
    private long _ticks;
    private int _buffUpdateRunning;

    /// <inheritdoc />
    public CatchUpExperienceConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new CatchUpExperienceConfiguration();

    /// <inheritdoc />
    public ValueTask CalculateExperienceAsync(Player player, ExperienceCalculationArgs args)
    {
        if (args.IsMasterExperience || this.GetMultiplier(player) is not { } multiplier)
        {
            return ValueTask.CompletedTask;
        }

        args.Experience *= multiplier;
        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var configuration = this.Configuration;
        if (configuration is null
            || gameContext is not IGameServerContext serverContext
            || !IsConfiguredServer(configuration, serverContext.Id))
        {
            return ValueTask.CompletedTask;
        }

        var interval = TimeSpan.FromMinutes(Math.Max(1, configuration.RefreshMinutes));
        if (this._cache.TryBeginRefresh(serverContext.Id, DateTime.UtcNow, interval))
        {
            _ = Task.Run(() => this.RefreshAsync(gameContext, serverContext.Id, configuration));
        }

        if (Interlocked.Increment(ref this._ticks) % BuffUpdateSeconds == 0 && Interlocked.CompareExchange(ref this._buffUpdateRunning, 1, 0) == 0)
        {
            _ = Task.Run(() => this.UpdateBuffsAsync(gameContext));
        }

        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Shows, changes or removes the buff of a player, depending on the bonus the player currently gets.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The task.</returns>
    internal async ValueTask UpdateBuffAsync(Player player)
    {
        var multiplier = this.GetMultiplier(player);
        player.MagicEffectList.TryGetEffect(CatchUpMagicEffect.EffectNumber, out var existing);
        var shown = (existing as CatchUpMagicEffect)?.Multiplier;
        if (multiplier == shown)
        {
            return;
        }

        if (existing is not null)
        {
            await existing.DisposeAsync().ConfigureAwait(false);
        }

        if (multiplier is { } value)
        {
            await player.MagicEffectList.AddEffectAsync(new CatchUpMagicEffect(value)).ConfigureAwait(false);
        }
    }

    private async Task UpdateBuffsAsync(GameContext gameContext)
    {
        try
        {
            await gameContext.ForEachPlayerAsync(async player =>
            {
                try
                {
                    if (player.PlayerState.CurrentState == PlayerState.EnteredWorld)
                    {
                        await this.UpdateBuffAsync(player).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    gameContext.LoggerFactory.CreateLogger<CatchUpExperiencePlugIn>().LogWarning(ex, "The catch-up experience buff of a player could not be updated.");
                }
            }).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Exchange(ref this._buffUpdateRunning, 0);
        }
    }

    /// <inheritdoc />
    public void ForceStart() => this._cache.ForceRefresh();

    /// <summary>
    /// Gets the multiplier of a place in the table.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="place">The place; 1 is the best.</param>
    /// <returns>The multiplier; 1 means no change.</returns>
    internal static float GetMultiplier(CatchUpExperienceConfiguration configuration, int place)
    {
        var band = configuration.Bands
            .Where(candidate => candidate.FromPlace <= place && candidate.Multiplier > 0)
            .OrderByDescending(candidate => candidate.FromPlace)
            .FirstOrDefault();
        return band?.Multiplier ?? 1f;
    }

    /// <summary>
    /// Determines whether a character is left out of the ranking and gets no bonus.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="account">The account of the character.</param>
    /// <param name="character">The character.</param>
    /// <returns><c>True</c>, if the character is not ranked.</returns>
    internal static bool IsExcluded(CatchUpExperienceConfiguration configuration, Account account, Character character)
    {
        return account.State != AccountState.Normal
            || account.IsBot
            || account.IsTemplate
            || character.CharacterStatus != CharacterStatus.Normal
            || configuration.ExcludedAccounts.Contains(account.LoginName, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Determines whether the catch-up experience applies to the game server.
    /// </summary>
    /// <param name="configuration">The configuration.</param>
    /// <param name="serverId">The game server id.</param>
    /// <returns><c>True</c>, if it applies.</returns>
    internal static bool IsConfiguredServer(CatchUpExperienceConfiguration configuration, byte serverId)
    {
        return configuration.OnlyServerId is not { } onlyServerId || onlyServerId == serverId;
    }

    /// <summary>
    /// Stores a ranking, as if it had been read from the database. Used by tests.
    /// </summary>
    /// <param name="serverId">The game server id.</param>
    /// <param name="rankedCharacterIds">The character ids, the best first.</param>
    internal void SetRanking(byte serverId, IReadOnlyList<Guid> rankedCharacterIds) => this._cache.Update(serverId, rankedCharacterIds, DateTime.UtcNow);

    /// <summary>
    /// Gets the multiplier of a player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The multiplier, or <c>null</c> if the player gets no bonus.</returns>
    internal float? GetMultiplier(Player player)
    {
        if (this.Configuration is not { } configuration
            || player.GameContext is not IGameServerContext serverContext
            || !IsConfiguredServer(configuration, serverContext.Id)
            || player.Account is not { } account
            || player.SelectedCharacter is not { } character
            || IsExcluded(configuration, account, character)
            || !this._cache.TryGetPlace(serverContext.Id, character.Id, out var place))
        {
            return null;
        }

        var multiplier = GetMultiplier(configuration, place);
        return multiplier == 1f ? null : multiplier;
    }

    private async Task RefreshAsync(GameContext gameContext, byte serverId, CatchUpExperienceConfiguration configuration)
    {
        try
        {
            var repository = gameContext.PersistenceContextProvider.CreateCatchUpRankingRepository();
            if (repository is null)
            {
                this._cache.Fail(serverId, DateTime.UtcNow);
                return;
            }

            var ranking = await repository.GetRankedCharacterIdsAsync(serverId, configuration.ExcludedAccounts).ConfigureAwait(false);
            this._cache.Update(serverId, ranking, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            this._cache.Fail(serverId, DateTime.UtcNow);
            gameContext.LoggerFactory.CreateLogger<CatchUpExperiencePlugIn>().LogWarning(ex,"The catch-up experience ranking of server {serverId} could not be read; the last ranking stays in use.", serverId);
        }
    }
}
