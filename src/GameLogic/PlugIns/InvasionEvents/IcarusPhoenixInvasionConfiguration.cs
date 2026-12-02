// <copyright file="IcarusPhoenixInvasionConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Interfaces;

/// <summary>
/// The configuration of the <see cref="IcarusPhoenixInvasionPlugIn"/>.
/// </summary>
/// <remarks>
/// <see cref="PeriodicTaskConfiguration.Timetable"/> contains the times at which the battle begins;
/// the announcement is made <see cref="PeriodicTaskConfiguration.PreStartMessageDelay"/> earlier.
/// All stats are first guesses which are meant to be tuned after testing.
/// </remarks>
public class IcarusPhoenixInvasionConfiguration : PeriodicInvasionConfiguration
{
    /// <summary>
    /// Gets the default configuration: every day the battle begins at 20:00 Latvian time (announced at 19:50),
    /// lasts 30 minutes, and runs on game server 0 only.
    /// </summary>
    public static IcarusPhoenixInvasionConfiguration Default => new()
    {
        TaskDuration = TimeSpan.FromMinutes(30),
        PreStartMessageDelay = TimeSpan.FromMinutes(10),
        Timetable = [new TimeOnly(20, 0)],
        StartMessage = "[{mapName}] The fallen angels gather around the Azure Phoenix! The battle for Loch's Feather begins in 10 minutes.",
        EndMessage = "[{mapName}] The Azure Phoenix was not defeated. The fallen angels withdraw.",
    };

    /// <summary>
    /// Gets or sets the ids of the game servers on which the event runs. When empty, it runs on every game server.
    /// </summary>
    [Display(Name = "Game Server Ids", Description = "The event runs only on these game servers (empty = all).", Order = 8)]
    public IList<byte> GameServerIds { get; set; } = [0];

    /// <summary>
    /// Gets or sets the id of the time zone in which the <see cref="PeriodicTaskConfiguration.Timetable"/> is read.
    /// </summary>
    [Display(Name = "Time Zone Id", Description = "For example Europe/Riga. If it is unknown on the server, the server time zone is used.", Order = 9)]
    public string TimeZoneId { get; set; } = "Europe/Riga";

    /// <summary>
    /// Gets or sets the number of the map of the event.
    /// </summary>
    [Display(Name = "Map Number", Description = "10 = Icarus.", Order = 10)]
    public ushort MapId { get; set; } = 10;

    /// <summary>
    /// Gets or sets the first x coordinate of the army area.
    /// </summary>
    [Display(Name = "Army Area X1", Order = 11)]
    public byte AreaX1 { get; set; } = 24;

    /// <summary>
    /// Gets or sets the first y coordinate of the army area. The front of the army is here.
    /// </summary>
    [Display(Name = "Army Area Y1", Order = 12)]
    public byte AreaY1 { get; set; } = 200;

    /// <summary>
    /// Gets or sets the last x coordinate of the army area.
    /// </summary>
    [Display(Name = "Army Area X2", Order = 13)]
    public byte AreaX2 { get; set; } = 54;

    /// <summary>
    /// Gets or sets the last y coordinate of the army area.
    /// </summary>
    [Display(Name = "Army Area Y2", Order = 14)]
    public byte AreaY2 { get; set; } = 240;

    /// <summary>
    /// Gets or sets the x coordinate at which the Phoenix appears.
    /// </summary>
    [Display(Name = "Phoenix X", Order = 15)]
    public byte PhoenixX { get; set; } = 34;

    /// <summary>
    /// Gets or sets the y coordinate at which the Phoenix appears.
    /// </summary>
    [Display(Name = "Phoenix Y", Order = 16)]
    public byte PhoenixY { get; set; } = 238;

    /// <summary>
    /// Gets or sets the distance between two angels in tiles (2 = every second tile).
    /// </summary>
    [Display(Name = "Angel Spacing", Description = "In tiles. 2 = one angel on every second tile.", Order = 17)]
    public byte Spacing { get; set; } = 2;

    /// <summary>
    /// Gets or sets the maximum number of angels; a bigger army is thinned out evenly. 0 = no limit.
    /// </summary>
    [Display(Name = "Maximum Angels", Description = "The army is thinned out to at most this many angels. 0 = no limit.", Order = 39)]
    public int MaximumAngels { get; set; } = 150;

    /// <summary>
    /// Gets or sets the monster numbers of the angels from the front rows to the back rows.
    /// </summary>
    [Display(Name = "Angels Front To Back", Description = "Fallen angel monster numbers (1114-1118), front rows first.", Order = 18)]
    public IList<short> AngelsFrontToBack { get; set; } = [1116, 1117, 1118, 1115, 1114];

    /// <summary>
    /// Gets or sets the direction which all angels and the Phoenix face when they appear.
    /// </summary>
    /// <remarks>
    /// SouthWest looks towards smaller y coordinates, which is where players come from (the corridor entrance).
    /// </remarks>
    [Display(Name = "Facing Direction", Description = "The direction all angels and the Phoenix face. SouthWest = towards the corridor entrance.", Order = 38)]
    public Direction FacingDirection { get; set; } = Direction.SouthWest;

    /// <summary>
    /// Gets or sets the number of the monster which is the boss of the event (the Azure Phoenix, 1121).
    /// </summary>
    [Display(Name = "Boss Monster Number", Description = "The monster number of the boss which appears after the army. 1121 = Azure Phoenix, 77 = Dark Phoenix.", Order = 40)]
    public short BossMonsterNumber { get; set; } = 1121;

    /// <summary>
    /// Gets or sets the number of Loch's Feathers which the event hands out.
    /// </summary>
    [Display(Name = "Feather Count", Description = "The top damage dealer gets the first one into the inventory; the others fall on the ground, one for each other participant.", Order = 19)]
    public int FeatherCount { get; set; } = 3;

    /// <summary>
    /// Gets or sets the share of the Phoenix's health which a player has to deal to qualify for a feather.
    /// </summary>
    [Display(Name = "Minimum Damage Share", Description = "0.25 = 25 % of the maximum health of the Phoenix.", Order = 20)]
    public double MinimumDamageShare { get; set; } = 0.25;

    /// <summary>
    /// Gets or sets the share of the boss's health which another player has to deal to count as a participant, who adds a feather on the ground.
    /// </summary>
    [Display(Name = "Participation Share", Description = "0.05 = 5 % of the maximum health of the boss. Each other player with at least this much damage adds one feather on the ground.", Order = 41)]
    public double ParticipationShare { get; set; } = 0.05;

    /// <summary>
    /// Gets or sets the maximum health of an angel.
    /// </summary>
    [Display(Name = "Angel Health", Order = 21)]
    public float AngelHealth { get; set; } = 30_000;

    /// <summary>
    /// Gets or sets the minimum physical damage of an angel.
    /// </summary>
    [Display(Name = "Angel Minimum Damage", Order = 22)]
    public float AngelMinimumDamage { get; set; } = 250;

    /// <summary>
    /// Gets or sets the maximum physical damage of an angel.
    /// </summary>
    [Display(Name = "Angel Maximum Damage", Order = 23)]
    public float AngelMaximumDamage { get; set; } = 350;

    /// <summary>
    /// Gets or sets the defense of an angel.
    /// </summary>
    [Display(Name = "Angel Defense", Order = 24)]
    public float AngelDefense { get; set; } = 300;

    /// <summary>
    /// Gets or sets the maximum health of the event Phoenix.
    /// </summary>
    [Display(Name = "Phoenix Health", Order = 25)]
    public float PhoenixHealth { get; set; } = 3_000_000;

    /// <summary>
    /// Gets or sets the minimum physical damage of the event Phoenix.
    /// </summary>
    [Display(Name = "Phoenix Minimum Damage", Order = 26)]
    public float PhoenixMinimumDamage { get; set; } = 400;

    /// <summary>
    /// Gets or sets the maximum physical damage of the event Phoenix.
    /// </summary>
    [Display(Name = "Phoenix Maximum Damage", Order = 27)]
    public float PhoenixMaximumDamage { get; set; } = 600;

    /// <summary>
    /// Gets or sets the defense of the event Phoenix.
    /// </summary>
    [Display(Name = "Phoenix Defense", Order = 28)]
    public float PhoenixDefense { get; set; } = 400;

    /// <summary>
    /// Gets or sets the amount of Zen which a killed angel drops.
    /// </summary>
    [Display(Name = "Angel Zen", Order = 29)]
    public uint AngelZen { get; set; } = 20_000;

    /// <summary>
    /// Gets or sets the chance that a killed angel drops a Spirit of the Dark Horse (0.001 = 0.1 %).
    /// </summary>
    [Display(Name = "Dark Horse Spirit Chance", Order = 30)]
    public double DarkHorseSpiritChance { get; set; } = 0.001;

    /// <summary>
    /// Gets or sets the chance that a killed angel drops a Spirit of the Dark Raven.
    /// </summary>
    [Display(Name = "Dark Raven Spirit Chance", Order = 31)]
    public double DarkRavenSpiritChance { get; set; } = 0.001;

    /// <summary>
    /// Gets or sets the chance that a killed angel drops a Crest of Monarch.
    /// </summary>
    [Display(Name = "Crest of Monarch Chance", Order = 32)]
    public double CrestOfMonarchChance { get; set; } = 0.001;

    /// <summary>
    /// Gets or sets the message shown one minute before the battle begins.
    /// </summary>
    [Display(Name = "One Minute Message", Order = 33)]
    public LocalizedString OneMinuteMessage { get; set; } = "[{mapName}] The battle against the fallen angels begins in 1 minute!";

    /// <summary>
    /// Gets or sets the message shown when the battle begins.
    /// </summary>
    [Display(Name = "Battle Message", Order = 34)]
    public LocalizedString BattleMessage { get; set; } = "[{mapName}] The battle has begun! Defeat every fallen angel to make the Azure Phoenix appear.";

    /// <summary>
    /// Gets or sets the message shown when the last angel has fallen and the Phoenix appears.
    /// </summary>
    [Display(Name = "Phoenix Appeared Message", Order = 35)]
    public LocalizedString PhoenixAppearedMessage { get; set; } = "[{mapName}] The army has fallen! The Azure Phoenix appears!";

    /// <summary>
    /// Gets or sets the message shown when the Phoenix was killed. The placeholder {winners} is replaced by the names.
    /// </summary>
    [Display(Name = "Phoenix Killed Message", Order = 36)]
    public LocalizedString PhoenixKilledMessage { get; set; } = "[{mapName}] The Azure Phoenix has been defeated! Loch's Feather goes to: {winners}";

    /// <summary>
    /// Gets or sets the message shown when the Phoenix was killed, but nobody dealt enough damage.
    /// </summary>
    [Display(Name = "Phoenix Killed Without Winner Message", Order = 37)]
    public LocalizedString PhoenixKilledNoWinnerMessage { get; set; } = "[{mapName}] The Azure Phoenix has been defeated, but nobody dealt enough damage to earn Loch's Feather.";

    /// <summary>
    /// Gets or sets the message shown when feathers fell on the ground; <c>{count}</c> is the number of feathers.
    /// </summary>
    [Display(Name = "Feathers On The Ground Message", Order = 42)]
    public LocalizedString FeathersOnGroundMessage { get; set; } = "[{mapName}] {count} more Loch's Feather(s) fell on the ground - fight for them!";
}
