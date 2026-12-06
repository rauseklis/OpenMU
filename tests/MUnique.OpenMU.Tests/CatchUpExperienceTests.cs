// <copyright file="CatchUpExperienceTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic.PlugIns;

/// <summary>
/// Tests the catch-up experience (a bonus which grows with the distance from the top of the ranking).
/// </summary>
[TestFixture]
public class CatchUpExperienceTests
{
    /// <summary>
    /// Tests the multiplier at the edges of every band of the default table (the 500x table).
    /// </summary>
    /// <param name="place">The place in the ranking.</param>
    /// <param name="expected">The expected multiplier.</param>
    [TestCase(1, 1.0f)]
    [TestCase(10, 1.0f)]
    [TestCase(11, 1.05f)]
    [TestCase(29, 1.05f)]
    [TestCase(30, 1.10f)]
    [TestCase(59, 1.10f)]
    [TestCase(60, 1.15f)]
    [TestCase(99, 1.15f)]
    [TestCase(100, 1.25f)]
    [TestCase(5000, 1.25f)]
    public void MultiplierFollowsTheBands(int place, float expected)
    {
        var configuration = new CatchUpExperienceConfiguration();

        Assert.That(CatchUpExperiencePlugIn.GetMultiplier(configuration, place), Is.EqualTo(expected));
    }

    /// <summary>
    /// Tests that the table can be changed completely, for example to the table of another server.
    /// </summary>
    [Test]
    public void BandsCanBeReplaced()
    {
        var configuration = new CatchUpExperienceConfiguration
        {
            Bands = [new(1, 1.0f), new(11, 1.1f), new(30, 1.2f), new(60, 1.3f), new(100, 1.4f)],
        };

        Assert.That(CatchUpExperiencePlugIn.GetMultiplier(configuration, 100), Is.EqualTo(1.4f));
        Assert.That(CatchUpExperiencePlugIn.GetMultiplier(configuration, 11), Is.EqualTo(1.1f));
    }

    /// <summary>
    /// Tests that an empty table, or places before the first band, give no bonus.
    /// </summary>
    [Test]
    public void NoBandMeansNoBonus()
    {
        Assert.That(CatchUpExperiencePlugIn.GetMultiplier(new CatchUpExperienceConfiguration { Bands = [] }, 500), Is.EqualTo(1f));
        Assert.That(CatchUpExperiencePlugIn.GetMultiplier(new CatchUpExperienceConfiguration { Bands = [new(50, 2f)] }, 49), Is.EqualTo(1f));
    }

    /// <summary>
    /// Tests that a multiplier which is zero or negative is ignored instead of removing the experience.
    /// </summary>
    [Test]
    public void InvalidMultiplierIsIgnored()
    {
        var configuration = new CatchUpExperienceConfiguration { Bands = [new(1, 0f), new(10, -2f)] };

        Assert.That(CatchUpExperiencePlugIn.GetMultiplier(configuration, 20), Is.EqualTo(1f));
    }

    /// <summary>
    /// Tests that the 500x server is the default, and that an empty server id applies to every server.
    /// </summary>
    [Test]
    public void ServerFilter()
    {
        var configuration = new CatchUpExperienceConfiguration();
        Assert.That(CatchUpExperiencePlugIn.IsConfiguredServer(configuration, 0), Is.True);
        Assert.That(CatchUpExperiencePlugIn.IsConfiguredServer(configuration, 1), Is.False);

        configuration.OnlyServerId = null;
        Assert.That(CatchUpExperiencePlugIn.IsConfiguredServer(configuration, 1), Is.True);
    }

    /// <summary>
    /// Tests which accounts and characters are left out of the ranking.
    /// </summary>
    [Test]
    public void ExcludedCharacters()
    {
        var configuration = new CatchUpExperienceConfiguration { ExcludedAccounts = ["TestUser"] };
        var normal = new Account { LoginName = "player1" };
        var character = new Character();

        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, normal, character), Is.False, "a normal player is ranked");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, new Account { LoginName = "testuser" }, character), Is.True, "listed test account (any case)");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, new Account { LoginName = "gm", State = AccountState.GameMaster }, character), Is.True, "game master");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, new Account { LoginName = "inv", State = AccountState.GameMasterInvisible }, character), Is.True, "invisible game master");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, new Account { LoginName = "spy", State = AccountState.Spectator }, character), Is.True, "spectator");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, new Account { LoginName = "bot", IsBot = true }, character), Is.True, "bot");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, new Account { LoginName = "tpl", IsTemplate = true }, character), Is.True, "template");
        Assert.That(CatchUpExperiencePlugIn.IsExcluded(configuration, normal, new Character { CharacterStatus = CharacterStatus.GameMaster }), Is.True, "game master character");
    }

    /// <summary>
    /// Tests that the ranking cache returns the places, and gives an unknown (new) character the last place.
    /// </summary>
    [Test]
    public void CacheGivesPlacesAndLastPlaceToNewCharacters()
    {
        var cache = new CatchUpRankingCache();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var newcomer = Guid.NewGuid();

        Assert.That(cache.TryGetPlace(0, first, out _), Is.False, "before the first read nobody gets a bonus");

        cache.Update(0, [first, second], DateTime.UtcNow);

        Assert.That(cache.TryGetPlace(0, first, out var firstPlace), Is.True);
        Assert.That(firstPlace, Is.EqualTo(1));
        Assert.That(cache.TryGetPlace(0, second, out var secondPlace), Is.True);
        Assert.That(secondPlace, Is.EqualTo(2));
        Assert.That(cache.TryGetPlace(0, newcomer, out var newcomerPlace), Is.True);
        Assert.That(newcomerPlace, Is.EqualTo(3), "a character created after the last read is last");
        Assert.That(cache.TryGetPlace(1, first, out _), Is.False, "every server has its own ranking");
    }

    /// <summary>
    /// Tests that the ranking is read once per interval, never twice at the same time, and again after a failure only after the interval.
    /// </summary>
    [Test]
    public void RefreshHappensOncePerInterval()
    {
        var cache = new CatchUpRankingCache();
        var start = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
        var interval = TimeSpan.FromMinutes(5);

        Assert.That(cache.TryBeginRefresh(0, start, interval), Is.True, "the first check reads");
        Assert.That(cache.TryBeginRefresh(0, start.AddSeconds(1), interval), Is.False, "a read is already running");

        cache.Update(0, [Guid.NewGuid()], start);
        Assert.That(cache.TryBeginRefresh(0, start.AddMinutes(4), interval), Is.False, "too early");
        Assert.That(cache.TryBeginRefresh(0, start.AddMinutes(5), interval), Is.True, "interval is over");

        cache.Fail(0, start.AddMinutes(5));
        Assert.That(cache.TryBeginRefresh(0, start.AddMinutes(6), interval), Is.False, "a failed read is not repeated every second");
        Assert.That(cache.TryBeginRefresh(0, start.AddMinutes(10), interval), Is.True);
        Assert.That(cache.TryBeginRefresh(1, start, interval), Is.True, "another server is independent");
    }

    /// <summary>
    /// Tests that the buff only displays the bonus: it has no power-ups (so it cannot change any experience formula), and its tooltip shows the percentage.
    /// </summary>
    /// <param name="multiplier">The multiplier of the buff.</param>
    /// <param name="expectedLine">The expected tooltip line.</param>
    [TestCase(1.25f, "Catch-up EXP: +25%")]
    [TestCase(1.05f, "Catch-up EXP: +5%")]
    public void BuffOnlyDisplaysThePercentage(float multiplier, string expectedLine)
    {
        using var effect = new CatchUpMagicEffect(multiplier);

        Assert.That(effect.Id, Is.EqualTo(188));
        Assert.That(effect.PowerUpElements, Is.Empty);
        var lines = GameLogic.MagicEffectTooltip.Build(effect, new Moq.Mock<MUnique.OpenMU.AttributeSystem.IAttributeSystem>().Object);
        Assert.That(lines, Has.Count.EqualTo(1));
        Assert.That(lines[0].Text, Is.EqualTo(expectedLine));
    }

    /// <summary>
    /// Tests that master experience is never changed, even when the character would get a bonus.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task MasterExperienceIsNotChanged()
    {
        var plugIn = new CatchUpExperiencePlugIn { Configuration = new CatchUpExperienceConfiguration() };
        var player = await PlayerTestHelper.CreatePlayerAsync().ConfigureAwait(false);
        var args = new ExperienceCalculationArgs(new Moq.Mock<GameLogic.IAttackable>().Object, true, 1000);

        await plugIn.CalculateExperienceAsync(player, args).ConfigureAwait(false);

        Assert.That(args.Experience, Is.EqualTo(1000));
    }
}
