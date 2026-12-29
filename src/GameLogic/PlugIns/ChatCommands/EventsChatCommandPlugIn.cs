// <copyright file="EventsChatCommandPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The command /events shows which events run now and when the next ones start.
/// </summary>
[PlugIn]
[Display(Name = "Events Chat Command", Description = "Handles the command /events, which shows the running events and the time until the next ones.")]
[Guid("2F6B9D14-8C37-4E5A-B1F0-6A4D3C2E9B78")]
[ChatCommandHelp(Command, CharacterStatus.Normal)]
public class EventsChatCommandPlugIn : IChatCommandPlugIn
{
    private const string Command = "/events";
    private const int ShownUpcoming = 8;

    /// <inheritdoc />
    public string Key => Command;

    /// <inheritdoc />
    public CharacterStatus MinCharacterStatusRequirement => CharacterStatus.Normal;

    /// <inheritdoc />
    public async ValueTask HandleCommandAsync(Player player, string command)
    {
        var gameContext = player.GameContext;
        var now = TimeOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, gameContext.ServerTimeZone));
        var events = gameContext.PlugInManager.GetActivePlugInsOf<IPeriodicTaskPlugIn>()
            .OfType<ITimedEventPlugIn>()
            .Select(e => (Name: GetName(e), Times: e.GetStartTimes(gameContext), Active: e.IsActive(gameContext)))
            .Where(e => e.Times.Count > 0)
            .ToList();

        foreach (var running in events.Where(e => e.Active))
        {
            await player.ShowBlueMessageAsync($"Active now: {running.Name}").ConfigureAwait(false);
        }

        var upcoming = events
            .Where(e => !e.Active)
            .Select(e => (e.Name, Wait: GetWait(e.Times, now)))
            .OrderBy(e => e.Wait)
            .Take(ShownUpcoming);
        foreach (var next in upcoming)
        {
            await player.ShowBlueMessageAsync($"{next.Name}: in {(int)next.Wait.TotalHours}:{next.Wait.Minutes:00}").ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Gets the time until the next start.
    /// </summary>
    /// <param name="startTimes">The start times of day.</param>
    /// <param name="now">The current time of day.</param>
    /// <returns>The time to wait.</returns>
    internal static TimeSpan GetWait(IEnumerable<TimeOnly> startTimes, TimeOnly now)
        => startTimes.Min(start => start - now);

    private static string GetName(ITimedEventPlugIn timedEvent)
    {
        var display = timedEvent.GetType().GetCustomAttribute<DisplayAttribute>();
        var name = display?.GetName() ?? timedEvent.GetType().Name;
        name = name.Replace("StartPlugIn", string.Empty, StringComparison.Ordinal)
            .Replace("PlugIn", string.Empty, StringComparison.Ordinal);

        // "BloodCastle" -> "Blood Castle"
        return Regex.Replace(name, "(?<=[a-z])(?=[A-Z])", " ");
    }
}
