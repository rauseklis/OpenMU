// <copyright file="WhiteRabbitBothServersTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests that the White Rabbit invasion runs on both game servers with 10 rabbits each in four maps.
/// </summary>
[TestFixture]
internal class WhiteRabbitBothServersTest
{
    private const ushort WhiteRabbit = 413;

    private static readonly ushort[] FourMaps = [0, 3, 2, 51]; // Lorencia, Noria, Devias, Elbeland

    /// <summary>
    /// A new database already has the invasion on both servers (empty = all) with 10 rabbits in four maps.
    /// </summary>
    [Test]
    public async Task NewDatabaseRunsOnBothServersAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        var invasion = GetPlugInConfiguration(configuration).GetConfiguration<WhiteRabbitInvasionConfiguration>(DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance)!;
        AssertBothServers(invasion);
        Assert.That(await WhiteRabbitBothServersInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);
    }

    /// <summary>
    /// The update turns the old live configuration (server 0 only, 15 rabbits, three maps) into both servers,
    /// 10 rabbits and four maps, keeps the other settings, and is idempotent.
    /// </summary>
    /// <param name="withReferenceMetadata">Whether the stored configuration has reference metadata, as written by the server.</param>
    [TestCase(true)]
    [TestCase(false)]
    public async Task UpdateSwitchesToBothServersAndKeepsTimesAsync(bool withReferenceMetadata)
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        var plugInConfiguration = GetPlugInConfiguration(configuration);

        var live = WhiteRabbitInvasionConfiguration.Default;
        live.GameServerIds = [0];
        live.Timetable = [new TimeOnly(21, 30)];
        live.Mobs = [new InvasionSpawnConfiguration(WhiteRabbit, 15, [0, 3, 2], SpawnMapStrategy.AllMaps)];
        plugInConfiguration.SetConfiguration(live, withReferenceMetadata ? DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance : null);

        var update = new WhiteRabbitBothServersUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var invasion = plugInConfiguration.GetConfiguration<WhiteRabbitInvasionConfiguration>(DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance)!;
        AssertBothServers(invasion);
        Assert.That(invasion.Timetable, Is.EqualTo(new[] { new TimeOnly(21, 30) }), "Other settings are kept.");
        Assert.That(update.IsMandatory, Is.True);
    }

    private static void AssertBothServers(WhiteRabbitInvasionConfiguration invasion)
    {
        Assert.That(invasion.GameServerIds, Is.Empty, "Empty = all servers.");
        var rabbit = invasion.Mobs.Single();
        Assert.That(rabbit.MonsterId, Is.EqualTo(WhiteRabbit));
        Assert.That(rabbit.Count, Is.EqualTo(10));
        Assert.That(rabbit.MapIds, Is.EqualTo(FourMaps));
        Assert.That(rabbit.IsSpawnOnAllMaps, Is.True);
    }

    private static PlugInConfiguration GetPlugInConfiguration(GameConfiguration configuration)
        => configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(WhiteRabbitInvasionPlugIn).GUID);

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
