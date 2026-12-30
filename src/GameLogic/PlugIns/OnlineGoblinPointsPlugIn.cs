// <copyright file="OnlineGoblinPointsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns;

using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.Offline;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives Goblin Points for the time played online. Offline leveling doesn't count.
/// The played time and the daily sum are kept in memory, so they start again after a server restart.
/// </summary>
[PlugIn]
[Display(Name = "Goblin Points for online time", Description = "Gives players Goblin Points for the time they play; offline leveling doesn't count.")]
[Guid("7A2E5C90-1D4B-4F38-A6E7-3B9C0D5F8E21")]
public class OnlineGoblinPointsPlugIn : IPeriodicTaskPlugIn, ISupportCustomConfiguration<OnlineGoblinPointsConfiguration>, ISupportDefaultCustomConfiguration
{
    private static readonly TimeSpan Step = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<string, Progress> _progress = new();
    private readonly ConcurrentDictionary<IGameContext, DateTime> _nextRun = new();

    /// <inheritdoc />
    public OnlineGoblinPointsConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var now = DateTime.UtcNow;
        if (this._nextRun.TryGetValue(gameContext, out var next) && now < next)
        {
            return;
        }

        this._nextRun[gameContext] = now + Step;
        var configuration = this.Configuration ??= new OnlineGoblinPointsConfiguration();
        var logger = gameContext.LoggerFactory.CreateLogger(this.GetType().Name);
        var players = await gameContext.GetPlayersAsync().ConfigureAwait(false);
        foreach (var player in players)
        {
            var points = this.AddPlayedMinute(player, configuration, DateOnly.FromDateTime(now));
            if (points > 0)
            {
                await GoblinPointsReward.GiveAsync(player, points, "Online time", logger).ConfigureAwait(false);
            }
        }
    }

    /// <inheritdoc />
    public void ForceStart() => this._nextRun.Clear();

    /// <inheritdoc />
    public object CreateDefaultConfig() => new OnlineGoblinPointsConfiguration();

    /// <summary>
    /// Counts one minute for the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="configuration">The configuration.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The Goblin Points which are due now.</returns>
    internal int AddPlayedMinute(Player player, OnlineGoblinPointsConfiguration configuration, DateOnly today)
    {
        if (player is OfflinePlayer
            || player.PlayerState.CurrentState != PlayerState.EnteredWorld
            || player.Account?.LoginName is not { } login)
        {
            return 0;
        }

        var progress = this._progress.GetOrAdd(login, _ => new Progress());
        lock (progress)
        {
            if (progress.Day != today)
            {
                progress.Day = today;
                progress.Given = 0;
            }

            progress.Played += Step;
            if (progress.Played < configuration.Interval)
            {
                return 0;
            }

            progress.Played = TimeSpan.Zero;
            var points = Math.Min(configuration.GoblinPoints, configuration.DailyLimit - progress.Given);
            points = Math.Max(0, points);
            progress.Given += points;
            return points;
        }
    }

    private sealed class Progress
    {
        public DateOnly Day { get; set; }

        public TimeSpan Played { get; set; }

        public int Given { get; set; }
    }
}
