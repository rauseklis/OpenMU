// <copyright file="TrafficCheckTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text;
using MUnique.OpenMU.GameLogic.AntiCheat;
using MUnique.OpenMU.Network.Packets.ClientToServer;

/// <summary>
/// Tests for <see cref="TrafficCheck"/>: the client reports what it sent, the server compares it with what it received.
/// </summary>
[TestFixture]
public class TrafficCheckTests
{
    private static readonly byte[] Key = Encoding.UTF8.GetBytes(TrafficCheck.DefaultKey);

    /// <summary>
    /// The numbers of an unchanged connection match: the server counted the report itself, the client did not yet.
    /// </summary>
    [Test]
    public void ReportOfAnUnchangedConnectionMatches()
    {
        var state = new TrafficReportState();
        var result = TrafficCheck.Compare(Key, state, 101, 5000 + TrafficCheck.ReportLength, 1, 100, 5000, TrafficCheck.Sign(Key, 1, 100, 5000));

        Assert.That(result, Is.EqualTo(TrafficCheck.Result.Match));
    }

    /// <summary>
    /// A program between client and server which adds a message (for example an automatic pickup) is found.
    /// </summary>
    [Test]
    public void AddedMessageIsAMismatch()
    {
        var state = new TrafficReportState();
        var result = TrafficCheck.Compare(Key, state, 102, 5007 + TrafficCheck.ReportLength, 1, 100, 5000, TrafficCheck.Sign(Key, 1, 100, 5000));

        Assert.That(result, Is.EqualTo(TrafficCheck.Result.Mismatch));
    }

    /// <summary>
    /// A report whose numbers were changed without the key has a wrong signature.
    /// </summary>
    [Test]
    public void ChangedReportHasABadSignature()
    {
        var state = new TrafficReportState();
        var signature = TrafficCheck.Sign(Key, 1, 100, 5000);
        var result = TrafficCheck.Compare(Key, state, 102, 5007 + TrafficCheck.ReportLength, 1, 101, 5007, signature);

        Assert.That(result, Is.EqualTo(TrafficCheck.Result.BadSignature));
    }

    /// <summary>
    /// An old report which is sent again is found.
    /// </summary>
    [Test]
    public void OldReportSentAgainIsFound()
    {
        var state = new TrafficReportState { LastSequence = 5 };
        var result = TrafficCheck.Compare(Key, state, 101, 5000 + TrafficCheck.ReportLength, 5, 100, 5000, TrafficCheck.Sign(Key, 5, 100, 5000));

        Assert.That(result, Is.EqualTo(TrafficCheck.Result.Replayed));
    }

    /// <summary>
    /// The report message has the length the check expects and its fields do not overlap the header.
    /// </summary>
    [Test]
    public void ReportMessageLayout()
    {
        var data = new byte[ClientTrafficReportRef.Length];
        var packet = new ClientTrafficReportRef(data);
        packet.Sequence = 7;
        packet.PacketCount = 100;
        packet.ByteCount = 5000;
        TrafficCheck.Sign(Key, 7, 100, 5000).CopyTo(packet.Signature);

        Assert.That(ClientTrafficReportRef.Length, Is.EqualTo(TrafficCheck.ReportLength));
        Assert.That((data[0], data[1], data[2]), Is.EqualTo(((byte)0xC1, (byte)TrafficCheck.ReportLength, (byte)0xFA)));
        ClientTrafficReport read = data.AsMemory();
        Assert.That((read.Sequence, read.PacketCount, read.ByteCount), Is.EqualTo((7u, 100u, 5000u)));
        Assert.That(data[15..31], Is.EqualTo(TrafficCheck.Sign(Key, 7, 100, 5000)));
    }
}
