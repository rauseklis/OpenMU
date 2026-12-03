// <copyright file="ImperialGuardianRewardsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.GameLogic.MiniGames.ImperialGuardian;

/// <summary>
/// Tests the rewards and the daily entry limit of the imperial guardian event.
/// </summary>
[TestFixture]
public class ImperialGuardianRewardsTest
{
    private const byte Sunday = ImperialGuardianEventDefinition.Sunday;

    /// <summary>
    /// Tests that the chances of the reward drops add up to 100%, so every reward drop is exactly one reward.
    /// </summary>
    [Test]
    public void RewardChancesAddUpToOneHundredPercent()
    {
        var definition = new ImperialGuardianEventDefinition();

        Assert.That(definition.RewardDrops.Sum(reward => reward.Chance), Is.EqualTo(1.0).Within(1e-9));
        Assert.That(definition.SundayRewardDrops.Sum(reward => reward.Chance), Is.EqualTo(1.0).Within(1e-9));
    }

    /// <summary>
    /// Tests the default rewards, as decided: goblin points, number of drops and experience.
    /// </summary>
    [Test]
    public void DefaultRewards()
    {
        var definition = new ImperialGuardianEventDefinition();

        Assert.That(definition.GetGoblinPoints(1), Is.EqualTo(20));
        Assert.That(definition.GetGoblinPoints(6), Is.EqualTo(20));
        Assert.That(definition.GetGoblinPoints(Sunday), Is.EqualTo(50));
        Assert.That(definition.GetRewardDropCount(1), Is.EqualTo(3));
        Assert.That(definition.GetRewardDropCount(Sunday), Is.EqualTo(5));
        Assert.That(definition.GetExperienceReward(390, 1), Is.EqualTo(1_000_000));
        Assert.That(definition.GetExperienceReward(390, Sunday), Is.EqualTo(2_000_000));
        Assert.That(definition.IsLimitedToOneEntryPerDay, Is.True);
    }

    /// <summary>
    /// Tests the chances of the single rewards.
    /// </summary>
    [Test]
    public void DefaultRewardChances()
    {
        var definition = new ImperialGuardianEventDefinition();

        double Weekday(string name) => definition.RewardDrops.Where(reward => reward.Name == name).Sum(reward => reward.Chance);
        double OnSunday(string name) => definition.SundayRewardDrops.Where(reward => reward.Name == name).Sum(reward => reward.Chance);

        Assert.That(Weekday("Jewel"), Is.EqualTo(0.36).Within(1e-9));
        Assert.That(Weekday("Box of Kundun +3") + Weekday("Box of Kundun +4"), Is.EqualTo(0.30).Within(1e-9));
        Assert.That(Weekday("Silver Box"), Is.EqualTo(0.20).Within(1e-9));
        Assert.That(Weekday("Golden Box"), Is.EqualTo(0.07).Within(1e-9));
        Assert.That(Weekday("Cherry Blossom Play-Box"), Is.EqualTo(0.05).Within(1e-9));
        Assert.That(Weekday("Feather of Condor"), Is.EqualTo(0.01).Within(1e-9));
        Assert.That(Weekday("Flame of Condor"), Is.EqualTo(0.01).Within(1e-9));

        Assert.That(OnSunday("Jewel"), Is.EqualTo(0.31).Within(1e-9));
        Assert.That(OnSunday("Box of Kundun +4") + OnSunday("Box of Kundun +5"), Is.EqualTo(0.35).Within(1e-9));
        Assert.That(OnSunday("Silver Box"), Is.EqualTo(0.20).Within(1e-9));
        Assert.That(OnSunday("Golden Box"), Is.EqualTo(0.10).Within(1e-9));
        Assert.That(OnSunday("Feather of Condor"), Is.EqualTo(0.02).Within(1e-9));
        Assert.That(OnSunday("Flame of Condor"), Is.EqualTo(0.02).Within(1e-9));
        Assert.That(OnSunday("Cherry Blossom Play-Box"), Is.Zero, "No play-box on sunday.");
        Assert.That(definition.SundayRewardDrops.Any(reward => reward.Items.Any(item => item is { Group: 13, Number: 37 })), Is.False, "No Horn of Fenrir.");
    }

    /// <summary>
    /// Tests that a Box of Kundun is the Box of Luck of level 7 + its plus.
    /// </summary>
    [Test]
    public void BoxOfKundunLevels()
    {
        var definition = new ImperialGuardianEventDefinition();
        var kundun = definition.RewardDrops.Concat(definition.SundayRewardDrops).Where(reward => reward.Name.StartsWith("Box of Kundun", StringComparison.Ordinal)).ToList();

        Assert.That(kundun, Is.Not.Empty);
        Assert.That(kundun.All(reward => reward.Items.Count == 1 && reward.Items[0] is { Group: 14, Number: 11 }), Is.True);
        Assert.That(kundun.Single(reward => reward.Name == "Box of Kundun +3").ItemLevel, Is.EqualTo(10));
        Assert.That(kundun.First(reward => reward.Name == "Box of Kundun +4").ItemLevel, Is.EqualTo(11));
        Assert.That(kundun.Single(reward => reward.Name == "Box of Kundun +5").ItemLevel, Is.EqualTo(12));
    }

    /// <summary>
    /// Tests that the random number selects the rewards in the order of the list, weighted by their chances.
    /// </summary>
    [Test]
    public void SelectRewardDrop()
    {
        var definition = new ImperialGuardianEventDefinition();

        Assert.That(definition.SelectRewardDrop(1, 0.0)!.Name, Is.EqualTo("Jewel"));
        Assert.That(definition.SelectRewardDrop(1, 0.3599)!.Name, Is.EqualTo("Jewel"));
        Assert.That(definition.SelectRewardDrop(1, 0.3601)!.Name, Is.EqualTo("Box of Kundun +3"));
        Assert.That(definition.SelectRewardDrop(1, 0.9999)!.Name, Is.EqualTo("Flame of Condor"));
        Assert.That(definition.SelectRewardDrop(Sunday, 0.0)!.Name, Is.EqualTo("Jewel"));
        Assert.That(definition.SelectRewardDrop(Sunday, 0.9999)!.Name, Is.EqualTo("Flame of Condor"));
        Assert.That(new ImperialGuardianEventDefinition { RewardDrops = [] }.SelectRewardDrop(1, 0.5), Is.Null);
    }

    /// <summary>
    /// Tests that a configuration which was stored before the rewards existed still gets the default rewards.
    /// </summary>
    [Test]
    public void OldConfigurationGetsDefaultRewards()
    {
        var definition = JsonSerializer.Deserialize<ImperialGuardianEventDefinition>("""{"SkillChance":10}""")!;

        Assert.That(definition.SkillChance, Is.EqualTo(10));
        Assert.That(definition.RewardDrops, Is.Not.Empty);
        Assert.That(definition.GetGoblinPoints(1), Is.EqualTo(20));
    }

    /// <summary>
    /// Tests that the configured rewards survive a round trip through JSON, as they are stored in the database.
    /// </summary>
    [Test]
    public void RewardsSurviveJsonRoundTrip()
    {
        var json = JsonSerializer.Serialize(new ImperialGuardianEventDefinition());
        var definition = JsonSerializer.Deserialize<ImperialGuardianEventDefinition>(json)!;

        Assert.That(definition.RewardDrops.Sum(reward => reward.Chance), Is.EqualTo(1.0).Within(1e-9));
        Assert.That(definition.SundayRewardDrops.First(reward => reward.Name == "Jewel").Items, Has.Count.EqualTo(5));
        Assert.That(definition.SundayRewardDrops.First(reward => reward.Name == "Box of Kundun +4").ItemLevel, Is.EqualTo(11));
    }

    /// <summary>
    /// Tests the daily entry limit: it remembers the day of the entry and is reset by the game master.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DailyEntryIsRememberedAndResetAsync()
    {
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var today = ImperialGuardianDailyEntry.GetToday(player.GameContext);

        Assert.That(ImperialGuardianDailyEntry.HasEnteredToday(player), Is.False);

        player.SelectedCharacter!.Attributes.Add(new StatAttribute(ImperialGuardianDailyEntry.LastEntryDay, today - 1));
        Assert.That(ImperialGuardianDailyEntry.HasEnteredToday(player), Is.False, "An entry of yesterday doesn't count.");

        player.SelectedCharacter.Attributes.Single(attribute => attribute.Definition == ImperialGuardianDailyEntry.LastEntryDay).Value = today;
        Assert.That(ImperialGuardianDailyEntry.HasEnteredToday(player), Is.True);

        Assert.That(ImperialGuardianDailyEntry.Reset(player), Is.True);
        Assert.That(ImperialGuardianDailyEntry.HasEnteredToday(player), Is.False);
        Assert.That(ImperialGuardianDailyEntry.Reset(player), Is.False, "Nothing to reset the second time.");
    }
}
