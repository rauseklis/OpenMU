// <copyright file="ImperialGuardianEventDefinition.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;

/// <summary>
/// Describes the run of the imperial guardian event.
/// </summary>
/// <remarks>
/// It's configured at the <see cref="ImperialGuardianFeaturePlugIn"/>, so it can be adapted in the admin panel.
/// The monsters of a zone are defined by the monster spawns of the event map with the trigger
/// <see cref="SpawnTrigger.OnceAtWaveStart"/>. Their wave number is the day of the week
/// (1 = monday, ..., 7 = sunday) multiplied by 10, plus the zone (starting at 0).
/// </remarks>
public class ImperialGuardianEventDefinition
{
    /// <summary>
    /// The day of the week of sunday, on which the event takes place on its own map.
    /// </summary>
    public const byte Sunday = 7;

    /// <summary>
    /// Gets or sets the time between the start of a zone and the appearance of its monsters,
    /// in which the players can gather. The first zone uses the enter duration of the mini game instead.
    /// </summary>
    public TimeSpan StandbyDuration { get; set; } = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Gets or sets the time in which the monsters of a zone have to be killed.
    /// </summary>
    public TimeSpan ZoneDuration { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Gets or sets a value indicating whether the next zone starts as soon as the monsters of a zone are killed.
    /// Otherwise, it starts when the time of the zone is over, like in the original game.
    /// </summary>
    public bool StartNextZoneWhenCleared { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the event can only be entered as member of a party.
    /// </summary>
    public bool IsPartyRequired { get; set; } = true;

    /// <summary>
    /// Gets or sets a fixed day of the week (1 = monday, ..., 7 = sunday) for the event, e.g. for testing.
    /// When it's 0, the current day of the week of the server is used.
    /// </summary>
    public byte FixedDay { get; set; }

    /// <summary>
    /// Gets or sets the numbers of the gates, which block the way until they're destroyed.
    /// </summary>
    public IList<short> BlockingGateNumbers { get; set; } = new List<short> { 524, 525, 527, 528 };

    /// <summary>
    /// Gets or sets the numbers of the gates and statues, which can be attacked as soon as the monsters of a zone appear.
    /// </summary>
    public IList<short> EarlyAttackableGateNumbers { get; set; } = new List<short> { 525, 528 };

    /// <summary>
    /// Gets or sets the numbers of the gates and statues, which can be attacked when all monsters of a zone are killed.
    /// </summary>
    public IList<short> LateAttackableGateNumbers { get; set; } = new List<short> { 524, 526, 527 };

    /// <summary>
    /// Gets or sets the numbers of the traps.
    /// </summary>
    public IList<short> TrapNumbers { get; set; } = new List<short> { 523 };

    /// <summary>
    /// Gets or sets the secromicon fragments, which are dropped by the bosses from monday to saturday.
    /// </summary>
    public IList<ImperialGuardianFragmentDrop> FragmentDrops { get; set; } = new List<ImperialGuardianFragmentDrop>
    {
        new() { MonsterNumber = 508, ItemNumber = 103 },
        new() { MonsterNumber = 509, ItemNumber = 104 },
        new() { MonsterNumber = 510, ItemNumber = 105 },
        new() { MonsterNumber = 511, ItemNumber = 106 },
        new() { MonsterNumber = 507, ItemNumber = 107 },
        new() { MonsterNumber = 506, ItemNumber = 108 },
    };

    /// <summary>
    /// Gets or sets the chances in percent to drop one, two, three, ... fragments.
    /// </summary>
    public IList<int> FragmentCountChances { get; set; } = new List<int> { 50, 29, 21 };

    /// <summary>
    /// Gets or sets the experience which the players get when the event has been completed,
    /// depending on their level (including the master level).
    /// </summary>
    public IList<ImperialGuardianExperienceReward> ExperienceRewards { get; set; } = new List<ImperialGuardianExperienceReward>
    {
        new() { MaximumPlayerLevel = int.MaxValue, Experience = 1_000_000 },
    };

    /// <summary>
    /// Gets or sets the multiplier of the experience reward on sunday.
    /// </summary>
    public int SundayExperienceMultiplier { get; set; } = 2;

    /// <summary>
    /// Gets or sets a value indicating whether a character can enter the event only once per day
    /// (in the time zone of the server). A game master can allow another entry with /igreset.
    /// </summary>
    public bool IsLimitedToOneEntryPerDay { get; set; } = true;

    /// <summary>
    /// Gets or sets the goblin points which every player gets when the event has been completed from monday to saturday.
    /// </summary>
    public int SuccessGoblinPoints { get; set; } = 20;

    /// <summary>
    /// Gets or sets the goblin points which every player gets when the event has been completed on sunday.
    /// </summary>
    public int SundaySuccessGoblinPoints { get; set; } = 50;

    /// <summary>
    /// Gets or sets the number of reward drops of a completed event from monday to saturday.
    /// </summary>
    public int RewardDropCount { get; set; } = 3;

    /// <summary>
    /// Gets or sets the number of reward drops of a completed event on sunday.
    /// </summary>
    public int SundayRewardDropCount { get; set; } = 5;

    /// <summary>
    /// Gets or sets the possible rewards of each reward drop from monday to saturday. Their chances add up to 100%.
    /// </summary>
    public IList<ImperialGuardianRewardDrop> RewardDrops { get; set; } = CreateWeekdayRewardDrops();

    /// <summary>
    /// Gets or sets the possible rewards of each reward drop on sunday. Their chances add up to 100%.
    /// </summary>
    public IList<ImperialGuardianRewardDrop> SundayRewardDrops { get; set; } = CreateSundayRewardDrops();

    /// <summary>
    /// Gets or sets the scaling of the monsters, depending on the highest level (including the master level)
    /// of the players. When it's empty, the monsters aren't scaled.
    /// </summary>
    public IList<ImperialGuardianMonsterScaling> MonsterScalings { get; set; } = new List<ImperialGuardianMonsterScaling>();

    /// <summary>
    /// Gets or sets the chance in percent, that a monster uses one of its skills instead of a normal attack.
    /// </summary>
    public int SkillChance { get; set; } = 30;

    /// <summary>
    /// Gets or sets the skills of the monsters. The skill numbers are the ones which the client uses for the animations.
    /// </summary>
    public IList<ImperialGuardianMonsterSkill> MonsterSkills { get; set; } = new List<ImperialGuardianMonsterSkill>
    {
        // Gaion
        ImperialGuardianMonsterSkill.Single(504, 67),
        ImperialGuardianMonsterSkill.Area(504, 64, 3, true),
        ImperialGuardianMonsterSkill.Area(504, 65, 5, false),
        ImperialGuardianMonsterSkill.Area(504, 66, 5, true),

        // Jerint
        ImperialGuardianMonsterSkill.Single(505, 55, 10, 5),
        ImperialGuardianMonsterSkill.Area(505, 61, 10, false),

        // Raymond
        ImperialGuardianMonsterSkill.Area(506, 60, 10, false, 30, 2),
        ImperialGuardianMonsterSkill.Area(506, 52, 10, false, 30, 2),

        // Ercanne
        ImperialGuardianMonsterSkill.Area(507, 62, 6, false),
        ImperialGuardianMonsterSkill.Area(507, 63, 3, false),

        // Daesuler
        ImperialGuardianMonsterSkill.Area(508, 57, 10, false),
        ImperialGuardianMonsterSkill.Area(508, 58, 5, true),

        // Vermont
        ImperialGuardianMonsterSkill.Area(509, 60, 10, false, 30, 2),
        ImperialGuardianMonsterSkill.Area(509, 61, 10, false),

        // Kato
        ImperialGuardianMonsterSkill.Area(510, 58, 5, true),
        ImperialGuardianMonsterSkill.Area(510, 60, 10, false, 30, 2),

        // Gallia
        ImperialGuardianMonsterSkill.Area(511, 58, 5, true),
        ImperialGuardianMonsterSkill.Area(511, 60, 10, false, 30, 2),

        // Quarter Master
        ImperialGuardianMonsterSkill.Area(512, 47, 6, false),
        ImperialGuardianMonsterSkill.Area(512, 48, 3, false),

        // Combat Instructor
        ImperialGuardianMonsterSkill.Area(513, 47, 6, false),
        ImperialGuardianMonsterSkill.Area(513, 49, 10, true),

        // Aticle's Head
        ImperialGuardianMonsterSkill.Area(514, 47, 6, false),
        ImperialGuardianMonsterSkill.Single(514, 50, 10, 5),

        // Dark Ghost
        ImperialGuardianMonsterSkill.Single(515, 51),
        ImperialGuardianMonsterSkill.Area(515, 52, 10, false, 30, 2),

        // Banshee
        ImperialGuardianMonsterSkill.Area(516, 47, 6, false),
        ImperialGuardianMonsterSkill.Area(516, 53, 10, false),

        // Head Mounter
        ImperialGuardianMonsterSkill.Area(517, 54, 3, false),
        ImperialGuardianMonsterSkill.Single(517, 55, 10, 5),
        ImperialGuardianMonsterSkill.Single(517, 56, 30, 2),
    };

    /// <summary>
    /// Gets or sets the remaining health in percent, at which the bosses get into rage and get stronger.
    /// When it's 0, they don't get into rage.
    /// </summary>
    public int RageHealthPercentage { get; set; }

    /// <summary>
    /// Gets or sets the number of the skill, which the client shows when a boss gets into rage.
    /// </summary>
    public short RageSkillNumber { get; set; } = 59;

    /// <summary>
    /// Gets or sets the numbers of the bosses, which can get into rage.
    /// </summary>
    public IList<short> RageMonsterNumbers { get; set; } = new List<short> { 504, 505, 506, 507, 508, 509, 510, 511 };

    /// <summary>
    /// Gets or sets the additional damage and defense of a boss in rage.
    /// </summary>
    public int RageBonus { get; set; } = 150;

    /// <summary>
    /// Gets the wave number of the monster spawns of a zone.
    /// </summary>
    /// <param name="day">The day of the week (1 = monday, ..., 7 = sunday).</param>
    /// <param name="zone">The zone, starting at 0.</param>
    /// <returns>The wave number.</returns>
    public static byte GetWaveNumber(byte day, int zone) => (byte)((day * 10) + zone);

    /// <summary>
    /// Gets the experience reward for a player.
    /// </summary>
    /// <param name="playerLevel">The level of the player, including the master level.</param>
    /// <param name="day">The day of the week.</param>
    /// <returns>The experience.</returns>
    public int GetExperienceReward(int playerLevel, byte day)
    {
        var experience = this.ExperienceRewards
            .OrderBy(reward => reward.MaximumPlayerLevel)
            .FirstOrDefault(reward => playerLevel <= reward.MaximumPlayerLevel)?.Experience ?? 0;
        return day == Sunday ? experience * this.SundayExperienceMultiplier : experience;
    }

    /// <summary>
    /// Gets the goblin points which every player gets when the event has been completed.
    /// </summary>
    /// <param name="day">The day of the week.</param>
    /// <returns>The goblin points.</returns>
    public int GetGoblinPoints(byte day) => day == Sunday ? this.SundaySuccessGoblinPoints : this.SuccessGoblinPoints;

    /// <summary>
    /// Gets the number of reward drops of a completed event.
    /// </summary>
    /// <param name="day">The day of the week.</param>
    /// <returns>The number of reward drops.</returns>
    public int GetRewardDropCount(byte day) => day == Sunday ? this.SundayRewardDropCount : this.RewardDropCount;

    /// <summary>
    /// Selects the reward of one reward drop.
    /// </summary>
    /// <param name="day">The day of the week.</param>
    /// <param name="random">A random number, at least 0 and less than 1.</param>
    /// <returns>The selected reward, or <c>null</c> if there are no rewards.</returns>
    public ImperialGuardianRewardDrop? SelectRewardDrop(byte day, double random)
    {
        var rewards = (day == Sunday ? this.SundayRewardDrops : this.RewardDrops).Where(reward => reward.Chance > 0).ToList();
        var threshold = random * rewards.Sum(reward => reward.Chance);
        foreach (var reward in rewards)
        {
            if (threshold < reward.Chance)
            {
                return reward;
            }

            threshold -= reward.Chance;
        }

        return rewards.LastOrDefault();
    }

    private static List<ImperialGuardianRewardDrop> CreateWeekdayRewardDrops() =>
    [
        Jewels(0.36),
        BoxOfKundun(3, 0.15),
        BoxOfKundun(4, 0.15),
        Reward("Silver Box", 0.20, 0, (14, 124)),
        Reward("Golden Box", 0.07, 0, (14, 123)),
        Reward("Cherry Blossom Play-Box", 0.05, 0, (14, 84)),
        Reward("Feather of Condor", 0.01, 0, (13, 53)),
        Reward("Flame of Condor", 0.01, 0, (13, 52)),
    ];

    private static List<ImperialGuardianRewardDrop> CreateSundayRewardDrops() =>
    [
        Jewels(0.31),
        BoxOfKundun(4, 0.175),
        BoxOfKundun(5, 0.175),
        Reward("Silver Box", 0.20, 0, (14, 124)),
        Reward("Golden Box", 0.10, 0, (14, 123)),
        Reward("Feather of Condor", 0.02, 0, (13, 53)),
        Reward("Flame of Condor", 0.02, 0, (13, 52)),
    ];

    /// <summary>
    /// Jewel of Chaos, Bless, Soul, Life and Creation, with an equal chance.
    /// </summary>
    private static ImperialGuardianRewardDrop Jewels(double chance) =>
        Reward("Jewel", chance, 0, (12, 15), (14, 13), (14, 14), (14, 16), (14, 22));

    /// <summary>
    /// A Box of Kundun is a Box of Luck (14, 11) of level 7 + its plus, e.g. level 11 for a Box of Kundun +4.
    /// </summary>
    private static ImperialGuardianRewardDrop BoxOfKundun(byte plus, double chance) =>
        Reward($"Box of Kundun +{plus}", chance, (byte)(7 + plus), (14, 11));

    private static ImperialGuardianRewardDrop Reward(string name, double chance, byte itemLevel, params (byte Group, short Number)[] items) => new()
    {
        Name = name,
        Chance = chance,
        ItemLevel = itemLevel,
        Items = items.Select(item => new ImperialGuardianRewardItem { Group = item.Group, Number = item.Number }).ToList(),
    };

    /// <summary>
    /// Gets the scaling of the monsters for the highest level of the players.
    /// </summary>
    /// <param name="playerLevel">The highest level of the players, including the master level.</param>
    /// <returns>The scaling, or <c>null</c> if the monsters aren't scaled.</returns>
    public ImperialGuardianMonsterScaling? GetMonsterScaling(int playerLevel)
    {
        return this.MonsterScalings
            .OrderBy(scaling => scaling.MaximumPlayerLevel)
            .FirstOrDefault(scaling => playerLevel <= scaling.MaximumPlayerLevel)
               ?? this.MonsterScalings.MaxBy(scaling => scaling.MaximumPlayerLevel);
    }

    /// <summary>
    /// Gets the number of fragments which a boss drops, based on the <see cref="FragmentCountChances"/>.
    /// </summary>
    /// <param name="randomPercent">A random number from 0 to 99.</param>
    /// <returns>The number of fragments.</returns>
    public int GetFragmentCount(int randomPercent)
    {
        var count = 0;
        foreach (var chance in this.FragmentCountChances)
        {
            count++;
            randomPercent -= chance;
            if (randomPercent < 0)
            {
                return count;
            }
        }

        return Math.Max(count, 1);
    }
}
