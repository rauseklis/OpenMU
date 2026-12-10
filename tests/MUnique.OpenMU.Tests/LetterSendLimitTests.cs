// <copyright file="LetterSendLimitTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Moq;
using MUnique.OpenMU.GameLogic.PlayerActions.Messenger;
using MUnique.OpenMU.GameLogic.Views.Messenger;

/// <summary>
/// Tests the limits of sending letters.
/// </summary>
[TestFixture]
public class LetterSendLimitTests
{
    /// <summary>
    /// Once the mailbox of the receiver is full, no more letters arrive and the sender pays nothing.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task FullMailboxRefusesFurtherLettersAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        player.GameContext.Configuration.MaximumInventoryMoney = int.MaxValue;
        player.GameContext.Configuration.MaximumLetters = 2;
        player.GameContext.Configuration.LetterSendPrice = 100;
        player.Money = 1000;
        var view = Mock.Get(player.ViewPlugIns.GetPlugIn<ILetterSendResultPlugIn>()!);
        var action = new LetterSendAction();

        for (uint id = 1; id <= 3; id++)
        {
            await action.SendLetterAsync(player, "Receiver", "Hello", "Title", 0, 0, id).ConfigureAwait(false);
        }

        view.Verify(v => v.LetterSendResultAsync(LetterSendSuccess.Success, 1), Times.Once);
        view.Verify(v => v.LetterSendResultAsync(LetterSendSuccess.Success, 2), Times.Once);
        view.Verify(v => v.LetterSendResultAsync(LetterSendSuccess.MailboxFull, 3), Times.Once);
        Assert.That(player.Money, Is.EqualTo(800));
    }
}
