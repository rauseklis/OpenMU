// <copyright file="IllusionTempleRewardsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.GameLogic.PlugIns.ChatCommands;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

/// <summary>
/// Tests the rewards and the game master command of the illusion temple.
/// </summary>
[TestFixture]
public class IllusionTempleRewardsTest
{
    /// <summary>
    /// Tests that a winner gets 1 Jewel of Chaos and as many extra items as the number of the temple.
    /// </summary>
    /// <param name="templeNumber">The number of the temple.</param>
    [TestCase(1)]
    [TestCase(3)]
    [TestCase(6)]
    public void PickItemsGivesChaosAndTempleNumberExtraItems(int templeNumber)
    {
        var configuration = IllusionTempleStartConfiguration.Default;

        var items = IllusionTempleRewards.PickItems(configuration, templeNumber, maximum => 0);

        Assert.That(items, Has.Count.EqualTo(1 + templeNumber));
        Assert.That(items[0], Is.SameAs(IllusionTempleRewards.JewelOfChaos));
        Assert.That(items.Skip(1), Is.All.SameAs(configuration.ExtraRewardItems[0]));
        Assert.That(items.Count(item => item is { Group: 12, Number: 15 }), Is.EqualTo(1), "Exactly one Jewel of Chaos.");
    }

    /// <summary>
    /// Tests that the extra items are picked by the random number, from the whole list.
    /// </summary>
    [Test]
    public void PickItemsUsesTheRandomNumber()
    {
        var configuration = IllusionTempleStartConfiguration.Default;
        var next = 0;

        var items = IllusionTempleRewards.PickItems(configuration, 6, maximum => next++ % maximum);

        Assert.That(items.Skip(1).Select(item => item.Name), Is.EqualTo(configuration.ExtraRewardItems.Take(6).Select(item => item.Name)));
    }

    /// <summary>
    /// Tests that the configuration, as it's stored in the database, survives a round trip through JSON.
    /// </summary>
    [Test]
    public void ConfigurationSurvivesJsonRoundTrip()
    {
        var json = JsonSerializer.Serialize(IllusionTempleStartConfiguration.Default);
        var configuration = JsonSerializer.Deserialize<IllusionTempleStartConfiguration>(json)!;

        Assert.That(configuration.Timetable, Has.Count.EqualTo(4));
        Assert.That(configuration.GetExperienceReward(6), Is.EqualTo(15_000_000));
        Assert.That(configuration.ExtraRewardItems, Has.Count.EqualTo(9));
        Assert.That(configuration.ExtraRewardItems.Single(item => item.Name == "Fruit of Command").Level, Is.EqualTo(4));
    }

    /// <summary>
    /// Tests that a configuration which was stored before the rewards existed still gets the default rewards.
    /// </summary>
    [Test]
    public void OldConfigurationGetsDefaultRewards()
    {
        var configuration = JsonSerializer.Deserialize<IllusionTempleStartConfiguration>("""{"TaskDuration":"00:15:00"}""")!;

        Assert.That(configuration.GetExperienceReward(1), Is.EqualTo(2_000_000));
        Assert.That(configuration.ChaosRewardCount, Is.EqualTo(1));
        Assert.That(configuration.ExtraRewardItems, Is.Not.Empty);
    }

    /// <summary>
    /// Tests the experience of a temple beyond the configured list: it's the one of the last temple.
    /// </summary>
    [Test]
    public void ExperienceOfUnknownTemple()
    {
        var configuration = new IllusionTempleStartConfiguration { ExperienceRewards = [100, 200] };

        Assert.That(configuration.GetExperienceReward(0), Is.Zero);
        Assert.That(configuration.GetExperienceReward(2), Is.EqualTo(200));
        Assert.That(configuration.GetExperienceReward(5), Is.EqualTo(200));
    }

    /// <summary>
    /// Tests the keys and the required status of the start and stop commands.
    /// </summary>
    [Test]
    public void ChatCommands()
    {
        Assert.That(new StartIllusionTempleEventChatCommandPlugIn().Key, Is.EqualTo("/startit"));
        Assert.That(new StartIllusionTempleEventChatCommandPlugIn().MinCharacterStatusRequirement, Is.EqualTo(CharacterStatus.GameMaster));
        Assert.That(new StopIllusionTempleEventChatCommandPlugIn().Key, Is.EqualTo("/stopit"));
        Assert.That(new StopIllusionTempleEventChatCommandPlugIn().MinCharacterStatusRequirement, Is.EqualTo(CharacterStatus.GameMaster));
    }

    /// <summary>
    /// Tests that the talk plug-ins of the temple NPCs work with their default NPC, when no NPC is configured.
    /// </summary>
    [Test]
    public void TalkPlugInsUseTheirDefaultNpc()
    {
        Assert.That(new IllusionTempleStoneStatueTalkPlugIn().DefaultNpcNumber, Is.EqualTo(380));
        Assert.That(new IllusionTempleAllianceStorageTalkPlugIn().DefaultNpcNumber, Is.EqualTo(383));
        Assert.That(new IllusionTempleIllusionStorageTalkPlugIn().DefaultNpcNumber, Is.EqualTo(384));
    }
}
