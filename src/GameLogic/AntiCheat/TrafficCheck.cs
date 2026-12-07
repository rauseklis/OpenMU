// <copyright file="TrafficCheck.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.AntiCheat;

using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;

/// <summary>
/// What the server received on the connection of a player.
/// </summary>
public interface IReceivedTraffic
{
    /// <summary>Gets the number of messages received on the connection so far, including the one being handled.</summary>
    long ReceivedPackets { get; }

    /// <summary>Gets the number of bytes (after decryption) received on the connection so far, including the message being handled.</summary>
    long ReceivedBytes { get; }

    /// <summary>Gets or sets the state of the traffic reports of the connection.</summary>
    TrafficReportState TrafficReports { get; }
}

/// <summary>The state of the traffic reports of one connection.</summary>
public sealed class TrafficReportState
{
    /// <summary>Gets or sets the sequence number of the last accepted report.</summary>
    public uint LastSequence { get; set; }

    /// <summary>Gets or sets the time of the last report, or <see cref="DateTime.MinValue"/> if none arrived yet.</summary>
    public DateTime LastReportUtc { get; set; } = DateTime.MinValue;

    /// <summary>Gets or sets the number of reports which did not match.</summary>
    public int Mismatches { get; set; }
}

/// <summary>
/// Compares what the game client says it has sent on its connection with what the server has received.
/// Messages travel in order over one connection, so both numbers must be equal. A program between the client and the
/// server which adds messages (for example automatic pickups or attacks) makes the server receive more than the client
/// sent; one which removes or changes the report breaks its signature or makes reports stop.
/// </summary>
public static class TrafficCheck
{
    /// <summary>The length of a report message, which is counted by the server but not yet by the client when it writes it.</summary>
    public const int ReportLength = 31;

    /// <summary>The key which is used when none is configured. Anyone can read it from the client program; a private key can be set through <see cref="KeyEnvironmentVariable"/>.</summary>
    public const string DefaultKey = "openmu-traffic-report-v1";

    /// <summary>The environment variable with the key of the report signature (same value as in the client build).</summary>
    public const string KeyEnvironmentVariable = "OPENMU_TRAFFIC_REPORT_KEY";

    private static readonly Lazy<byte[]> Key = new(() => Encoding.UTF8.GetBytes(Environment.GetEnvironmentVariable(KeyEnvironmentVariable) is { Length: > 0 } key ? key : DefaultKey));

    /// <summary>The result of a check.</summary>
    public enum Result
    {
        /// <summary>The numbers are equal.</summary>
        Match,

        /// <summary>The server received more or other messages than the client sent.</summary>
        Mismatch,

        /// <summary>The signature of the report is wrong: it was not made by the client program.</summary>
        BadSignature,

        /// <summary>The sequence number did not increase: an old report was sent again.</summary>
        Replayed,
    }

    /// <summary>Computes the signature of a report.</summary>
    /// <param name="key">The key.</param>
    /// <param name="sequence">The sequence number.</param>
    /// <param name="packets">The number of messages.</param>
    /// <param name="bytes">The number of bytes.</param>
    /// <returns>The first 16 bytes of the HMAC-SHA256.</returns>
    public static byte[] Sign(byte[] key, uint sequence, uint packets, uint bytes)
    {
        Span<byte> data = stackalloc byte[12];
        BinaryPrimitives.WriteUInt32LittleEndian(data, sequence);
        BinaryPrimitives.WriteUInt32LittleEndian(data[4..], packets);
        BinaryPrimitives.WriteUInt32LittleEndian(data[8..], bytes);
        return HMACSHA256.HashData(key, data)[..16];
    }

    /// <summary>
    /// Compares a report with what the server received, without side effects.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="state">The report state of the connection.</param>
    /// <param name="receivedPackets">The messages received so far, including the report.</param>
    /// <param name="receivedBytes">The bytes received so far, including the report.</param>
    /// <param name="sequence">The sequence number of the report.</param>
    /// <param name="packets">The number of messages the client sent before the report.</param>
    /// <param name="bytes">The number of bytes the client sent before the report.</param>
    /// <param name="signature">The signature of the report.</param>
    /// <returns>The result.</returns>
    public static Result Compare(byte[] key, TrafficReportState state, long receivedPackets, long receivedBytes, uint sequence, uint packets, uint bytes, ReadOnlySpan<byte> signature)
    {
        if (!CryptographicOperations.FixedTimeEquals(Sign(key, sequence, packets, bytes), signature))
        {
            return Result.BadSignature;
        }

        if (sequence <= state.LastSequence)
        {
            return Result.Replayed;
        }

        // Only the number of messages decides: the byte length of encrypted messages can differ between what the
        // client wrote and what the server decrypted, so the bytes are only written to the log.
        var expectedPackets = unchecked((uint)(receivedPackets - 1));
        return packets == expectedPackets ? Result.Match : Result.Mismatch;
    }

    /// <summary>
    /// Checks a report of the client of a player, logs and records what does not match and, in enforce mode,
    /// disconnects the player.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="traffic">What the server received on the connection of the player.</param>
    /// <param name="sequence">The sequence number of the report.</param>
    /// <param name="packets">The number of messages the client sent before the report.</param>
    /// <param name="bytes">The number of bytes the client sent before the report.</param>
    /// <param name="signature">The signature of the report.</param>
    /// <returns>The result of the check.</returns>
    public static async ValueTask<Result> CheckAsync(Player player, IReceivedTraffic traffic, uint sequence, uint packets, uint bytes, ReadOnlyMemory<byte> signature)
    {
        var configuration = AntiCheatState.GetConfiguration(player.GameContext);
        if (configuration.TrafficMode == AntiCheatMode.Off)
        {
            return Result.Match;
        }

        var state = traffic.TrafficReports;
        var result = Compare(Key.Value, state, traffic.ReceivedPackets, traffic.ReceivedBytes, sequence, packets, bytes, signature.Span);
        var now = DateTime.UtcNow;
        var isFirst = state.LastReportUtc == DateTime.MinValue;
        var gap = isFirst ? TimeSpan.Zero : now - state.LastReportUtc;
        if (result is Result.Match or Result.Mismatch)
        {
            state.LastSequence = sequence;
        }

        state.LastReportUtc = now;
        if (gap > TimeSpan.FromSeconds(configuration.TrafficReportMaximumGapSeconds))
        {
            Report(player, configuration, "traffic.gap", $"no report for {gap.TotalSeconds:F0} s");
        }

        if (result == Result.Match)
        {
            if (isFirst)
            {
                player.Logger.LogInformation(
                    "[AC] rule=traffic.first mode={Mode} account={Account} character={Character} packets={Packets} result=Match",
                    configuration.TrafficMode,
                    AntiCheatState.HashForLog(player.Account?.LoginName ?? string.Empty),
                    player.SelectedCharacter?.Name ?? string.Empty,
                    packets);
            }

            return result;
        }

        state.Mismatches++;
        var detail = $"result={result} sequence={sequence} client packets={packets} bytes={bytes} server packets={traffic.ReceivedPackets - 1} bytes={traffic.ReceivedBytes - ReportLength}";
        Report(player, configuration, "traffic." + result.ToString().ToLowerInvariant(), detail);
        if (configuration.TrafficMode == AntiCheatMode.Enforce)
        {
            await player.DisconnectAsync().ConfigureAwait(false);
        }

        return result;
    }

    /// <summary>
    /// Called when the session of a player ends: a logged-in session without any report is recorded (old client, or a
    /// program between client and server which removes the reports).
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="traffic">What the server received on the connection of the player.</param>
    /// <param name="sessionLength">How long the player was logged in.</param>
    public static void OnSessionEnd(Player player, IReceivedTraffic traffic, TimeSpan sessionLength)
    {
        var configuration = AntiCheatState.GetConfiguration(player.GameContext);
        if (configuration.TrafficMode == AntiCheatMode.Off || player.Account is null)
        {
            return;
        }

        var last = traffic.TrafficReports.LastReportUtc;
        if (last == DateTime.MinValue && sessionLength > TimeSpan.FromSeconds(configuration.TrafficReportMaximumGapSeconds))
        {
            Report(player, configuration, "traffic.none", $"no report during {sessionLength.TotalMinutes:F0} min");
        }
    }

    private static void Report(Player player, AntiCheatConfiguration configuration, string rule, string detail)
    {
        AntiCheatState.TrafficFindings.Add(1);
        player.Logger.LogWarning(
            "[AC] rule={Rule} mode={Mode} account={Account} character={Character} {Detail} action={Action}",
            rule,
            configuration.TrafficMode,
            AntiCheatState.HashForLog(player.Account?.LoginName ?? string.Empty),
            player.SelectedCharacter?.Name ?? string.Empty,
            detail,
            configuration.TrafficMode == AntiCheatMode.Enforce && rule is not ("traffic.gap" or "traffic.none") ? "disconnect" : "allow");
        Combat.SessionEventPublisher.Publish(player, Combat.SessionEventKind.TrafficFinding, $"rule={rule};{detail}");
    }
}
