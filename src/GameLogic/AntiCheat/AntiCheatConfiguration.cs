// <copyright file="AntiCheatConfiguration.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.AntiCheat;

/// <summary>
/// The configuration of the generic protective measures (login throttle, connection limits, idle timeouts).
/// The compiled defaults are deliberately loose and every measure starts in <see cref="AntiCheatMode.Shadow"/>;
/// the values in use are set in the admin panel.
/// </summary>
public class AntiCheatConfiguration
{
    /// <summary>Gets or sets the mode of the login throttle.</summary>
    public AntiCheatMode LoginMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets the failures allowed for one account from one address within the window.</summary>
    public int LoginPairMaxFailures { get; set; } = 10;

    /// <summary>Gets or sets the window of <see cref="LoginPairMaxFailures"/> in seconds.</summary>
    public int LoginPairWindowSeconds { get; set; } = 600;

    /// <summary>Gets or sets how long an account/address pair is refused after reaching the limit, in seconds.</summary>
    public int LoginPairLockSeconds { get; set; } = 300;

    /// <summary>Gets or sets the failures allowed for one address (all accounts) within the window.</summary>
    public int LoginIpMaxFailures { get; set; } = 60;

    /// <summary>Gets or sets the window of <see cref="LoginIpMaxFailures"/> in seconds.</summary>
    public int LoginIpWindowSeconds { get; set; } = 600;

    /// <summary>Gets or sets how long an address is refused after reaching the limit, in seconds.</summary>
    public int LoginIpLockSeconds { get; set; } = 600;

    /// <summary>Gets or sets the failures for one account (from any address) after which answers get delayed.</summary>
    public int LoginAccountTarpitFailures { get; set; } = 30;

    /// <summary>
    /// Gets or sets the failures for one account (from any address) within <see cref="LoginPairWindowSeconds"/> after which
    /// the account only accepts attempts from addresses which logged in to it successfully before. 0 switches this off.
    /// </summary>
    public int LoginAccountLockFailures { get; set; } = 50;

    /// <summary>Gets or sets how long an account stays restricted to known addresses, in seconds.</summary>
    public int LoginAccountLockSeconds { get; set; } = 900;

    /// <summary>Gets or sets the delay in milliseconds applied by the tarpit.</summary>
    public int LoginTarpitDelayMs { get; set; } = 500;

    /// <summary>Gets or sets how many password checks may run at the same time.</summary>
    public int LoginMaxConcurrentPasswordChecks { get; set; } = 4;

    /// <summary>Gets or sets how long a login waits for a free password check slot, in milliseconds.</summary>
    public int LoginPasswordCheckQueueTimeoutMs { get; set; } = 5000;

    /// <summary>Gets or sets the factor by which the login limits grow for trusted addresses.</summary>
    public int LoginTrustedMultiplier { get; set; } = 5;

    /// <summary>Gets or sets the addresses which get <see cref="LoginTrustedMultiplier"/>.</summary>
    public List<string> LoginTrustedIps { get; set; } = new();

    /// <summary>Gets or sets the mode of the connection limits.</summary>
    public AntiCheatMode ConnectionMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets the concurrent connections allowed per address (all game servers together).</summary>
    public int ConnectionMaxConcurrentPerIp { get; set; } = 40;

    /// <summary>Gets or sets the new connections allowed per address within a minute.</summary>
    public int ConnectionMaxNewPerIpPerMinute { get; set; } = 120;

    /// <summary>Gets or sets the connections per game server which have not logged in yet.</summary>
    public int ConnectionMaxPreLoginPerServer { get; set; } = 300;

    /// <summary>Gets or sets after how many seconds a connection which did not log in gets closed.</summary>
    public int ConnectionPreLoginTimeoutSeconds { get; set; } = 60;

    /// <summary>Gets or sets the mode of the idle timeout.</summary>
    public AntiCheatMode IdleMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets after how many seconds without any packet a logged-in connection gets closed.</summary>
    public int IdleNoPacketTimeoutSeconds { get; set; } = 600;

    /// <summary>
    /// Gets or sets the mode of the client build check. It only observes (logs and counts) in every mode; refusing
    /// unknown builds is not implemented.
    /// </summary>
    public AntiCheatMode BuildMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>
    /// Gets or sets the mode of the traffic check: the client reports how many messages it sent, the server compares them
    /// with what it received (Enforce disconnects on a mismatch or a forged report).
    /// </summary>
    public AntiCheatMode TrafficMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets after how many seconds without a traffic report a session is reported.</summary>
    public int TrafficReportMaximumGapSeconds { get; set; } = 120;

    /// <summary>Gets or sets the mode of the reach check of melee hits (a hit from further away than the maximum distance).</summary>
    public AntiCheatMode HitReachMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets the largest distance in tiles between the player and the target of a melee hit. Loose on purpose: ranged weapons use the same request.</summary>
    public int HitReachMaximumDistance { get; set; } = 10;

    /// <summary>Gets or sets the mode of the reach check of dropping an item on the ground (a drop far away from the player).</summary>
    public AntiCheatMode DropReachMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets the largest distance in tiles between the player and the cell where an item is dropped.</summary>
    public int DropReachMaximumDistance { get; set; } = 8;

    /// <summary>Gets or sets the mode of the limit for the distance moved without walking, as some skills do it.</summary>
    public AntiCheatMode InstantMoveMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets the window of <see cref="InstantMoveMaximumTilesPerWindow"/> in seconds.</summary>
    public int InstantMoveWindowSeconds { get; set; } = 3;

    /// <summary>Gets or sets the tiles which a player may move without walking within one window.</summary>
    public int InstantMoveMaximumTilesPerWindow { get; set; } = 40;

    /// <summary>Gets or sets the mode of the limit for packets which make a handler fail (Enforce disconnects a connection which exceeds it).</summary>
    public AntiCheatMode PacketErrorMode { get; set; } = AntiCheatMode.Shadow;

    /// <summary>Gets or sets how many failing packets per minute a connection may cause before it is reported (and, in enforce mode, disconnected).</summary>
    public int PacketErrorMaximumPerMinute { get; set; } = 100;

    /// <summary>Gets or sets how many failing packets per minute and connection are written to the log in detail.</summary>
    public int PacketErrorDetailLogsPerMinute { get; set; } = 5;

    /// <summary>
    /// Gets or sets the mode of the reach check of NPC windows: the window of an NPC is closed when the player walks further
    /// than <see cref="NpcReachMaximumDistance"/> away from it, and an NPC which is that far away can not be talked to.
    /// Closing a window is no sanction, so this is enforced by default.
    /// </summary>
    public AntiCheatMode NpcReachMode { get; set; } = AntiCheatMode.Enforce;

    /// <summary>Gets or sets the largest distance in tiles between the player and an NPC whose window is open.</summary>
    public int NpcReachMaximumDistance { get; set; } = 12;

    /// <summary>Gets or sets the serials of the client builds which are allowed. Nothing is compared while the list is empty.</summary>
    public List<string> AllowedBuildSerials { get; set; } = new();
}
