// <copyright file="BattlegroundSchedulePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.Battlegrounds;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The start times of the Arena PvP event.
/// </summary>
public class BattlegroundScheduleConfiguration
{
    /// <summary>
    /// Gets or sets the daily start times in server time. Empty = only game masters start the event.
    /// </summary>
    [Display(Name = "Timetable", Description = "Daily start times of the Arena PvP sign-up (server 0 only).")]
    public IList<TimeOnly> Timetable { get; set; } = [new(7, 30), new(14, 30), new(19, 30)];
}

/// <summary>
/// Opens the sign-up of the Arena PvP event at the configured times, on the server with the id 0.
/// </summary>
[PlugIn]
[Display(Name = nameof(BattlegroundSchedulePlugIn), Description = "Starts the Arena PvP event at its times (server 0 only).")]
[Guid("D3A1F6B8-2C47-4E95-A0BD-6F18C9E47A25")]
public sealed class BattlegroundSchedulePlugIn : IPeriodicTaskPlugIn, ISupportCustomConfiguration<BattlegroundScheduleConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    public BattlegroundScheduleConfiguration? Configuration { get; set; }

    /// <inheritdoc />
    public object CreateDefaultConfig() => new BattlegroundScheduleConfiguration();

    /// <inheritdoc />
    public async ValueTask ExecuteTaskAsync(GameContext gameContext)
    {
        var configuration = this.Configuration ??= new BattlegroundScheduleConfiguration();
        if (gameContext is not IGameServerContext { Id: 0 }
            || !new PeriodicTaskConfiguration { Timetable = configuration.Timetable }.IsItTimeToStart(gameContext.ServerTimeZone))
        {
            return;
        }

        // A repeated call within the start window is refused, because the sign-up is already open.
        var logger = gameContext.LoggerFactory.CreateLogger(nameof(BattlegroundSchedulePlugIn));
        await BattlegroundStarter.TryOpenSignupAsync(gameContext, logger).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void ForceStart()
    {
        // Game masters use /startpvp.
    }
}
