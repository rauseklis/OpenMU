// <copyright file="ImperialGuardianChatCommandsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;

/// <summary>
/// Tests the game master commands of the imperial guardian and doppelganger events.
/// </summary>
[TestFixture]
public class ImperialGuardianChatCommandsTest
{
    /// <summary>
    /// Tests the keys and the required status of the commands.
    /// </summary>
    [Test]
    public void KeysAndStatus()
    {
        IChatCommandPlugIn[] commands = [new StartImperialGuardianChatCommandPlugIn(), new ResetImperialGuardianEntryChatCommandPlugIn(), new StartDoppelgangerChatCommandPlugIn()];

        Assert.That(commands.Select(command => command.Key), Is.EqualTo(new[] { "/startig", "/igreset", "/startdoppel" }));
        Assert.That(commands.Select(command => command.MinCharacterStatusRequirement), Is.All.EqualTo(CharacterStatus.GameMaster));
    }

    /// <summary>
    /// Tests that /igreset allows a player who entered today to enter again.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task ResetCommandClearsTheDailyEntryAsync()
    {
        var gameMaster = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        gameMaster.SelectedCharacter!.CharacterStatus = CharacterStatus.GameMaster;
        var target = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        target.SelectedCharacter!.Name = "Entered";
        ((GameLogic.GameContext)gameMaster.GameContext).PlayersByCharacterName.TryAdd("Entered", target);
        target.SelectedCharacter.Attributes.Add(new StatAttribute(ImperialGuardianDailyEntry.LastEntryDay, ImperialGuardianDailyEntry.GetToday(gameMaster.GameContext)));
        Assert.That(ImperialGuardianDailyEntry.HasEnteredToday(target), Is.True);

        await new ResetImperialGuardianEntryChatCommandPlugIn().HandleCommandAsync(gameMaster, "/igreset Entered").ConfigureAwait(false);

        Assert.That(ImperialGuardianDailyEntry.HasEnteredToday(target), Is.False);
    }
}
