// <copyright file="TimedEventList.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text.RegularExpressions;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Information about one timed event, as shown in the client's event window.
/// </summary>
/// <param name="Name">The display name of the event.</param>
/// <param name="Wait">The time until the next start; <see cref="TimeSpan.Zero"/> when it's active now.</param>
/// <param name="IsActive">A value indicating whether the event runs right now.</param>
public readonly record struct TimedEventInfo(string Name, TimeSpan Wait, bool IsActive);

/// <summary>
/// Collects the running and upcoming timed events, so a client can show them in a window.
/// </summary>
public static class TimedEventList
{
    /// <summary>
    /// Collects the timed events which have start times, active ones first, then by the time until their next start.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The collected events.</returns>
    public static IReadOnlyList<TimedEventInfo> Collect(IGameContext gameContext)
    {
        var now = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, gameContext.ServerTimeZone));
        var plugIns = gameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>().ToList();
        var scheduled = plugIns
            .OfType<IScheduledEventPlugIn>()
            .Select(e => (Wait: e.GetTimeUntilStart(gameContext), Active: e.IsActive(gameContext), Name: GetDisplayName(e.GetType())))
            .Where(e => e.Active || e.Wait is not null)
            .Select(e => new TimedEventInfo(e.Name, e.Active ? TimeSpan.Zero : e.Wait!.Value, e.Active));

        return plugIns
            .OfType<ITimedEventPlugIn>()
            .Select(e => (Times: e.GetStartTimes(gameContext), Active: e.IsActive(gameContext), Name: GetDisplayName(e.GetType())))
            .Where(e => e.Times.Count > 0)
            .Select(e => new TimedEventInfo(e.Name, e.Active ? TimeSpan.Zero : GetWait(e.Times, now), e.Active))
            .Concat(scheduled)
            .OrderByDescending(e => e.IsActive)
            .ThenBy(e => e.Wait)
            .ToList();
    }

    /// <summary>
    /// Gets the time until the next start. <see cref="TimeOnly"/> subtraction wraps into [0, 24h),
    /// so the minimum over all start times is the time until the next one, even over midnight.
    /// </summary>
    /// <param name="startTimes">The start times of day.</param>
    /// <param name="now">The current time of day.</param>
    /// <returns>The time to wait.</returns>
    internal static TimeSpan GetWait(IEnumerable<TimeOnly> startTimes, TimeOnly now)
        => startTimes.Min(start => start - now);

    /// <summary>
    /// Gets a readable name for the event, e.g. "Blood Castle" for the <c>BloodCastleStartPlugIn</c>.
    /// </summary>
    /// <param name="timedEventType">The type of the timed event plugin.</param>
    /// <returns>The readable name.</returns>
    internal static string GetDisplayName(Type timedEventType)
    {
        var display = timedEventType.GetCustomAttribute<DisplayAttribute>();
        var name = display?.GetName() ?? timedEventType.Name;
        name = name.Replace("StartPlugIn", string.Empty, StringComparison.Ordinal)
            .Replace("PlugIn", string.Empty, StringComparison.Ordinal);

        // "BloodCastle" -> "Blood Castle"
        return Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ");
    }
}
