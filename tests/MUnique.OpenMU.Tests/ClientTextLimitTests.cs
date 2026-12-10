// <copyright file="ClientTextLimitTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text;
using MUnique.OpenMU.GameServer.RemoteView;

/// <summary>
/// Tests that texts of other players are shortened to what the game client has room for.
/// </summary>
[TestFixture]
public class ClientTextLimitTests
{
    /// <summary>
    /// A text which fits stays as it is.
    /// </summary>
    [Test]
    public void ShortTextIsNotChanged()
    {
        var text = new string('a', ClientTextLimit.ChatMessage);

        Assert.That(ClientTextLimit.Apply(text, ClientTextLimit.ChatMessage), Is.EqualTo(text));
    }

    /// <summary>
    /// A too long text is cut, without splitting a character.
    /// </summary>
    /// <param name="character">The repeated character.</param>
    [TestCase("a")]
    [TestCase("ž")]
    [TestCase("€")]
    [TestCase("😀")]
    public void LongTextIsCutToTheLimit(string character)
    {
        var text = string.Concat(Enumerable.Repeat(character, 300));

        var result = ClientTextLimit.Apply(text, ClientTextLimit.ChatMessage);

        Assert.That(Encoding.UTF8.GetByteCount(result), Is.LessThanOrEqualTo(ClientTextLimit.ChatMessage));
        Assert.That(Encoding.UTF8.GetByteCount(result), Is.GreaterThan(ClientTextLimit.ChatMessage - 4));
        Assert.That(text, Does.StartWith(result));
        Assert.That(result.Length % character.Length, Is.Zero);
    }
}
