// <copyright file="IllusionTempleStartConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

using MUnique.OpenMU.GameLogic.MiniGames;

/// <summary>
/// The configuration of the illusion temple event: when it starts, and what the winners get.
/// </summary>
public class IllusionTempleStartConfiguration : MiniGameStartConfiguration
{
    /// <summary>
    /// Gets the default configuration for Illusion Temple.
    /// </summary>
    public static IllusionTempleStartConfiguration Default =>
        new()
        {
            PreStartMessageDelay = TimeSpan.Zero,
            EntranceOpenedMessage = "Illusion Temple entrance is open and closes in {0} minute(s).",
            EntranceClosedMessage = "Illusion Temple entrance closed.",
            TaskDuration = TimeSpan.FromMinutes(15),
            Timetable = [new TimeOnly(1, 30), new TimeOnly(7, 30), new TimeOnly(13, 30), new TimeOnly(19, 30)],
        };

    /// <summary>
    /// Gets or sets the minimum number of players which are needed to start a temple. Two teams need at least two players.
    /// </summary>
    public int MinimumPlayerCount { get; set; } = 2;

    /// <summary>
    /// Gets or sets the experience of every winner, by temple: the first entry is for temple 1, the second for temple 2 and so on.
    /// It's a fixed amount which isn't multiplied by the experience rate of the server.
    /// </summary>
    public IList<long> ExperienceRewards { get; set; } = [2_000_000, 4_000_000, 8_000_000, 10_000_000, 12_000_000, 15_000_000];

    /// <summary>
    /// Gets or sets the temple (by its number) of which the winners get master experience instead of normal experience.
    /// 0 means that no temple gives master experience.
    /// </summary>
    public byte MasterExperienceTemple { get; set; } = 6;

    /// <summary>
    /// Gets or sets the number of Jewels of Chaos which every winner gets.
    /// </summary>
    public int ChaosRewardCount { get; set; } = 1;

    /// <summary>
    /// Gets or sets how many extra items a winner gets for each temple number, e.g. 1 means 1 item in temple 1 and 6 items in temple 6.
    /// </summary>
    public int ExtraRewardsPerTemple { get; set; } = 1;

    /// <summary>
    /// Gets or sets the items of which the extra items are picked, each with the same chance.
    /// </summary>
    public IList<IllusionTempleRewardItem> ExtraRewardItems { get; set; } = CreateDefaultExtraRewardItems();

    /// <summary>
    /// Gets the experience which a winner of the specified temple gets.
    /// </summary>
    /// <param name="templeNumber">The number of the temple, starting at 1.</param>
    /// <returns>The experience.</returns>
    public long GetExperienceReward(int templeNumber)
    {
        if (this.ExperienceRewards.Count == 0 || templeNumber < 1)
        {
            return 0;
        }

        return this.ExperienceRewards[Math.Min(templeNumber, this.ExperienceRewards.Count) - 1];
    }

    /// <summary>
    /// Gets the number of extra items which a winner of the specified temple gets.
    /// </summary>
    /// <param name="templeNumber">The number of the temple, starting at 1.</param>
    /// <returns>The number of extra items.</returns>
    public int GetExtraRewardCount(int templeNumber) => Math.Max(0, templeNumber) * Math.Max(0, this.ExtraRewardsPerTemple);

    private static List<IllusionTempleRewardItem> CreateDefaultExtraRewardItems() =>
    [
        new() { Name = "Jewel of Bless", Group = 14, Number = 13 },
        new() { Name = "Jewel of Soul", Group = 14, Number = 14 },
        new() { Name = "Jewel of Life", Group = 14, Number = 16 },
        new() { Name = "Jewel of Creation", Group = 14, Number = 22 },
        new() { Name = "Fruit of Energy", Group = 13, Number = 15, Level = 0 },
        new() { Name = "Fruit of Vitality", Group = 13, Number = 15, Level = 1 },
        new() { Name = "Fruit of Agility", Group = 13, Number = 15, Level = 2 },
        new() { Name = "Fruit of Strength", Group = 13, Number = 15, Level = 3 },
        new() { Name = "Fruit of Command", Group = 13, Number = 15, Level = 4 },
    ];
}
