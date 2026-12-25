// <copyright file="PacketStringTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text;
using MUnique.OpenMU.Network.Packets;

/// <summary>
/// Tests writing texts into fixed size fields of packets.
/// </summary>
[TestFixture]
public class PacketStringTests
{
    /// <summary>
    /// A text which fits is written completely.
    /// </summary>
    [Test]
    public void TextWhichFitsIsWritten()
    {
        var buffer = new byte[10];

        buffer.AsSpan().WriteString("Hello", Encoding.UTF8);

        Assert.That(buffer.AsSpan().ExtractString(0, 10, Encoding.UTF8), Is.EqualTo("Hello"));
    }

    /// <summary>
    /// A text which is too long is cut instead of failing.
    /// </summary>
    [Test]
    public void TooLongTextIsCut()
    {
        var buffer = new byte[10];

        buffer.AsSpan().WriteString("Start Dark Skeleton Invasion in Elbeland", Encoding.UTF8);

        Assert.That(buffer.AsSpan().ExtractString(0, 10, Encoding.UTF8), Is.EqualTo("Start Dark"));
    }

    /// <summary>
    /// A multi-byte character which doesn't fit completely isn't written partially.
    /// </summary>
    [Test]
    public void CharacterIsNotCutInTheMiddle()
    {
        var buffer = new byte[4];

        buffer.AsSpan().WriteString("abč\u20ac", Encoding.UTF8);

        Assert.That(buffer.AsSpan().ExtractString(0, 4, Encoding.UTF8), Is.EqualTo("abč"));
    }
}
