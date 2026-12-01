// <copyright file="ImperialGuardianDailyEntry.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;

using MUnique.OpenMU.AttributeSystem;

/// <summary>
/// Remembers on which day a character entered the imperial guardian event the last time, so that it can be
/// limited to one entry per day. The day is stored as a character attribute, so it survives a restart of the server.
/// </summary>
public static class ImperialGuardianDailyEntry
{
    /// <summary>
    /// Gets the character attribute which holds the day of the last entry (<see cref="DateOnly.DayNumber"/>
    /// in the time zone of the server), or 0 if the character may enter.
    /// </summary>
    public static AttributeDefinition LastEntryDay { get; } = new(
        new Guid("9A4E2C61-7B3D-4F85-B1E6-3C8D5F0A2E71"),
        "Imperial Guardian last entry day",
        "The day (DateOnly.DayNumber in the server time zone) on which the character entered the Imperial Guardian event the last time. 0 means the character may enter.");

    /// <summary>
    /// Gets the current day number in the time zone of the server.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    /// <returns>The current day number.</returns>
    public static int GetToday(IGameContext gameContext)
    {
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, gameContext.ServerTimeZone)).DayNumber;
    }

    /// <summary>
    /// Determines whether the player already entered the event today.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player already entered the event today.</returns>
    public static bool HasEnteredToday(Player player)
    {
        return FindMarker(player) is { } marker && (int)marker.Value == GetToday(player.GameContext);
    }

    /// <summary>
    /// Remembers that the player entered the event today.
    /// </summary>
    /// <param name="player">The player.</param>
    public static void MarkEnteredToday(Player player)
    {
        SetMarker(player, GetToday(player.GameContext));
    }

    /// <summary>
    /// Allows the player to enter the event again today.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns><c>true</c>, if the player had entered the event today.</returns>
    public static bool Reset(Player player)
    {
        var hadEntered = HasEnteredToday(player);
        SetMarker(player, 0);
        return hadEntered;
    }

    private static StatAttribute? FindMarker(Player player) => player.SelectedCharacter?.Attributes
        .FirstOrDefault(attribute => attribute.Definition == LastEntryDay);

    private static void SetMarker(Player player, int day)
    {
        if (FindMarker(player) is { } marker)
        {
            marker.Value = day;
            return;
        }

        if (day == 0 || player.SelectedCharacter is not { } character)
        {
            return;
        }

        if (player.GameContext.Configuration.Attributes.FirstOrDefault(attribute => attribute == LastEntryDay) is not { } configured)
        {
            // Without the attribute in the configuration (added by the update 205), the entry can't be stored.
            player.Logger.LogWarning("The attribute '{attribute}' is missing in the configuration, so the daily entry of {character} isn't stored.", LastEntryDay.Designation, character.Name);
            return;
        }

        character.Attributes.Add(player.PersistenceContext.CreateNew<StatAttribute>(configured, (float)day));
    }
}
