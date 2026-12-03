// <copyright file="CastleSiegePerServerTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.CastleSiege;
using MUnique.OpenMU.Persistence.InMemory;
using BasicModel = MUnique.OpenMU.Persistence.BasicModel;

/// <summary>
/// Tests that every game server has its own castle, registrations and siege day.
/// </summary>
[TestFixture]
public class CastleSiegePerServerTests
{
    private const byte InfernoServerId = 0;
    private const byte EmberServerId = 1;

    /// <summary>
    /// Verifies that a day shift of one moves the battle from Saturday to Sunday, and that the rest of the week follows.
    /// </summary>
    /// <param name="utcTime">The current UTC time.</param>
    /// <param name="dayShift">The day shift of the server.</param>
    /// <param name="expectedState">The expected state.</param>
    [TestCase("2026-12-05T21:00:00Z", 0, CastleSiegeState.Start)]
    [TestCase("2026-12-06T21:00:00Z", 0, CastleSiegeState.Idle1)]
    [TestCase("2026-12-05T21:00:00Z", 1, CastleSiegeState.Notify)]
    [TestCase("2026-12-06T19:00:00Z", 1, CastleSiegeState.Ready)]
    [TestCase("2026-12-06T21:00:00Z", 1, CastleSiegeState.Start)]
    [TestCase("2026-12-06T22:03:00Z", 1, CastleSiegeState.End)]
    [TestCase("2026-12-06T23:00:00Z", 1, CastleSiegeState.EndCycle)]
    [TestCase("2026-12-07T12:00:00Z", 1, CastleSiegeState.Idle1)]
    [TestCase("2026-12-08T12:00:00Z", 1, CastleSiegeState.RegisterGuild)]
    public void DayShiftMovesTheWeeklySchedule(string utcTime, int dayShift, CastleSiegeState expectedState)
    {
        var schedule = new CastleSiegeSchedule(CreateSchedule(), dayShift);
        var utcNow = DateTime.Parse(utcTime, null, System.Globalization.DateTimeStyles.AdjustToUniversal);

        var period = schedule.GetCurrentPeriod(utcNow);

        Assert.Multiple(() =>
        {
            Assert.That(period.State, Is.EqualTo(expectedState));
            Assert.That(period.StartUtc, Is.LessThanOrEqualTo(utcNow));
            Assert.That(period.EndUtc, Is.GreaterThan(utcNow));
        });
    }

    /// <summary>
    /// Verifies that the battle on the shifted server takes two hours on Sunday, like on Saturday without the shift.
    /// </summary>
    [Test]
    public void ShiftedBattleRunsOnSundayEvening()
    {
        var schedule = new CastleSiegeSchedule(CreateSchedule(), 1);

        var period = schedule.GetCurrentPeriod(new DateTime(2026, 12, 6, 21, 0, 0, DateTimeKind.Utc));

        Assert.Multiple(() =>
        {
            Assert.That(period.StartUtc, Is.EqualTo(new DateTime(2026, 12, 6, 20, 0, 0, DateTimeKind.Utc)));
            Assert.That(period.EndUtc, Is.EqualTo(new DateTime(2026, 12, 6, 22, 0, 0, DateTimeKind.Utc)));
        });
    }

    /// <summary>
    /// Verifies that the context of a game server uses its own day shift.
    /// </summary>
    [Test]
    public async ValueTask ContextUsesTheDayShiftOfItsServerAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        var inferno = new CastleSiegeContext(fixture.CreateServer(InfernoServerId, dayShift: 1).Object, fixture.Configuration);
        var ember = new CastleSiegeContext(fixture.CreateServer(EmberServerId).Object, fixture.Configuration);
        var saturdayBattle = new DateTime(2026, 12, 5, 21, 0, 0, DateTimeKind.Utc);

        await inferno.InitializeAsync(saturdayBattle).ConfigureAwait(false);
        await ember.InitializeAsync(saturdayBattle).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(ember.CurrentState, Is.EqualTo(CastleSiegeState.Start));
            Assert.That(inferno.CurrentState, Is.EqualTo(CastleSiegeState.Notify));
        });
    }

    /// <summary>
    /// Verifies that every game server keeps its own castle state: the second server gets a new castle,
    /// and saving it does not change the castle of the first server.
    /// </summary>
    [Test]
    public async ValueTask EveryServerKeepsItsOwnCastleAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        var inferno = new CastleSiegeContext(fixture.CreateServer(InfernoServerId).Object, fixture.Configuration);
        var ember = new CastleSiegeContext(fixture.CreateServer(EmberServerId).Object, fixture.Configuration);
        var utcNow = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        await inferno.InitializeAsync(utcNow).ConfigureAwait(false);
        await ember.InitializeAsync(utcNow).ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(inferno.SiegeData.TributeMoney, Is.EqualTo(42), "Inferno keeps the existing castle.");
            Assert.That(ember.SiegeData.TributeMoney, Is.EqualTo(0), "Ember gets its own new castle.");
            Assert.That(ember.SiegeData.Id, Is.Not.EqualTo(inferno.SiegeData.Id));
        });

        ember.SiegeData.TributeMoney = 1000;
        await ember.SaveOwnerAsync().ConfigureAwait(false);
        inferno.SiegeData.TributeMoney = 7;
        await inferno.SaveOwnerAsync().ConfigureAwait(false);

        using var persistenceContext = fixture.PersistenceContextProvider.CreateNewTypedContext(typeof(CastleSiegeData), false, fixture.GameConfiguration);
        var rows = (await persistenceContext.GetAsync<CastleSiegeData>().ConfigureAwait(false)).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(rows, Has.Count.EqualTo(2));
            Assert.That(rows.Single(row => row.GameServerId == InfernoServerId).TributeMoney, Is.EqualTo(7));
            Assert.That(rows.Single(row => row.GameServerId == EmberServerId).TributeMoney, Is.EqualTo(1000));
        });
    }

    /// <summary>
    /// Verifies that the guild registrations are separate per game server: a server sees only its own registrations,
    /// and clearing them at the end of its cycle keeps the registrations of the other server.
    /// </summary>
    [Test]
    public async ValueTask RegistrationsAreSeparatePerServerAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        var inferno = new CastleSiegeContext(fixture.CreateServer(InfernoServerId).Object, fixture.Configuration);
        var ember = new CastleSiegeContext(fixture.CreateServer(EmberServerId).Object, fixture.Configuration);
        var utcNow = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        await inferno.InitializeAsync(utcNow).ConfigureAwait(false);
        await ember.InitializeAsync(utcNow).ConfigureAwait(false);

        var emberGuildId = Guid.NewGuid();
        var emberRegistration = await ember.AddRegistrationAsync(emberGuildId, "Ember").ConfigureAwait(false);

        Assert.Multiple(() =>
        {
            Assert.That(emberRegistration.GameServerId, Is.EqualTo(EmberServerId));
            Assert.That(inferno.RegisteredGuilds.Keys, Is.EquivalentTo(new[] { fixture.InfernoGuildId }));
            Assert.That(ember.RegisteredGuilds.Keys, Is.EquivalentTo(new[] { emberGuildId }));
        });

        await ember.ClearRegistrationsAsync().ConfigureAwait(false);

        using var persistenceContext = fixture.PersistenceContextProvider.CreateNewTypedContext(typeof(CastleSiegeGuildRegistration), false, fixture.GameConfiguration);
        var registrations = (await persistenceContext.GetAsync<CastleSiegeGuildRegistration>().ConfigureAwait(false)).ToList();
        Assert.That(registrations.Select(registration => registration.GuildId), Is.EquivalentTo(new[] { fixture.InfernoGuildId }));
    }

    /// <summary>
    /// Verifies that the minimum guild members can be set per game server and fall back to the configuration.
    /// </summary>
    [Test]
    public async ValueTask MinimumMembersCanBeSetPerServerAsync()
    {
        var fixture = await CreateFixtureAsync().ConfigureAwait(false);
        fixture.Configuration.RegisterMinMembers = 20;

        var withOverride = new CastleSiegeContext(fixture.CreateServer(InfernoServerId, minMembers: 1).Object, fixture.Configuration);
        var withoutOverride = new CastleSiegeContext(fixture.CreateServer(EmberServerId).Object, fixture.Configuration);

        Assert.Multiple(() =>
        {
            Assert.That(withOverride.RegisterMinMembers, Is.EqualTo(1));
            Assert.That(withoutOverride.RegisterMinMembers, Is.EqualTo(20));
        });
    }

    private static IEnumerable<CastleSiegeStateScheduleEntry> CreateSchedule()
    {
        yield return CreateScheduleEntry(CastleSiegeState.Idle1, DayOfWeek.Sunday, 0, 0);
        yield return CreateScheduleEntry(CastleSiegeState.RegisterGuild, DayOfWeek.Monday, 0, 0);
        yield return CreateScheduleEntry(CastleSiegeState.Idle2, DayOfWeek.Tuesday, 0, 0);
        yield return CreateScheduleEntry(CastleSiegeState.RegisterMark, DayOfWeek.Wednesday, 0, 0);
        yield return CreateScheduleEntry(CastleSiegeState.Idle3, DayOfWeek.Thursday, 0, 0);
        yield return CreateScheduleEntry(CastleSiegeState.Notify, DayOfWeek.Friday, 0, 0);
        yield return CreateScheduleEntry(CastleSiegeState.Ready, DayOfWeek.Saturday, 18, 0);
        yield return CreateScheduleEntry(CastleSiegeState.Start, DayOfWeek.Saturday, 20, 0);
        yield return CreateScheduleEntry(CastleSiegeState.End, DayOfWeek.Saturday, 22, 0);
        yield return CreateScheduleEntry(CastleSiegeState.EndCycle, DayOfWeek.Saturday, 22, 5);
    }

    private static CastleSiegeStateScheduleEntry CreateScheduleEntry(CastleSiegeState state, DayOfWeek dayOfWeek, byte hour, byte minute)
    {
        return new CastleSiegeStateScheduleEntry
        {
            State = state,
            DayOfWeek = dayOfWeek,
            Hour = hour,
            Minute = minute,
        };
    }

    private static async ValueTask<TestFixture> CreateFixtureAsync()
    {
        var persistenceContextProvider = new InMemoryPersistenceContextProvider();
        using var context = persistenceContextProvider.CreateNewContext();
        var gameConfiguration = context.CreateNew<BasicModel.GameConfiguration>();
        var configuration = context.CreateNew<BasicModel.CastleSiegeConfiguration>();
        configuration.Enabled = true;
        foreach (var entry in CreateSchedule())
        {
            var persistentEntry = context.CreateNew<CastleSiegeStateScheduleEntry>();
            persistentEntry.State = entry.State;
            persistentEntry.DayOfWeek = entry.DayOfWeek;
            persistentEntry.Hour = entry.Hour;
            persistentEntry.Minute = entry.Minute;
            configuration.StateSchedule.Add(persistentEntry);
        }

        gameConfiguration.CastleSiegeConfiguration = configuration;

        // The castle and the registration which existed before the castles were separated belong to server 0.
        var siegeData = context.CreateNew<CastleSiegeData>();
        siegeData.TributeMoney = 42;
        var infernoGuildId = Guid.NewGuid();
        var registration = context.CreateNew<CastleSiegeGuildRegistration>();
        registration.GuildId = infernoGuildId;
        registration.GuildName = "Inferno";
        await context.SaveChangesAsync().ConfigureAwait(false);

        return new(persistenceContextProvider, gameConfiguration, configuration, infernoGuildId);
    }

    private sealed record TestFixture(
        InMemoryPersistenceContextProvider PersistenceContextProvider,
        GameConfiguration GameConfiguration,
        CastleSiegeConfiguration Configuration,
        Guid InfernoGuildId)
    {
        internal Mock<IGameServerContext> CreateServer(byte serverId, byte dayShift = 0, int? minMembers = null)
        {
            var server = new Mock<IGameServerContext>();
            server.SetupGet(game => game.Id).Returns(serverId);
            server.SetupGet(game => game.CastleSiegeDayShift).Returns(dayShift);
            server.SetupGet(game => game.CastleSiegeRegisterMinMembers).Returns(minMembers);
            server.SetupGet(game => game.Configuration).Returns(this.GameConfiguration);
            server.SetupGet(game => game.PersistenceContextProvider).Returns(this.PersistenceContextProvider);
            server.SetupGet(game => game.LoggerFactory).Returns(NullLoggerFactory.Instance);
            return server;
        }
    }
}
