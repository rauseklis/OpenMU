// <copyright file="GoldenDragonMessagesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests that the Golden Invasion is announced as the Golden Dragon invasion.
/// </summary>
[TestFixture]
internal class GoldenDragonMessagesTest
{
    private static readonly DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler Handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;

    /// <summary>
    /// Registers the string converter which the server registers at its start (see Startup/Program.cs), so that the
    /// messages are written and read as on the live server.
    /// </summary>
    [SetUp]
    public void RegisterServerConverters()
    {
        JsonConverterRegistry.ClearConverters();
        JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
    }

    /// <summary>
    /// Removes the converter again.
    /// </summary>
    [TearDown]
    public void ClearServerConverters() => JsonConverterRegistry.ClearConverters();

    /// <summary>
    /// The stored old messages are replaced, a changed one stays, also when applied twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateChangesOldMessagesAndKeepsOwnTextsAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        var plugInConfiguration = configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(GoldenInvasionPlugIn).GUID);

        var live = plugInConfiguration.GetConfiguration<PeriodicInvasionConfiguration>(Handler)!;
        live.StartMessage = GoldenDragonMessagesUpdatePlugIn.OldStartMessage;
        live.EndMessage = "Own text";
        plugInConfiguration.SetConfiguration(live, Handler);

        var update = new GoldenDragonMessagesUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var invasion = plugInConfiguration.GetConfiguration<PeriodicInvasionConfiguration>(Handler)!;
        Assert.That(invasion.StartMessage.Value, Is.EqualTo("Golden Dragon invasion in {mapName}!"));
        Assert.That(invasion.EndMessage.Value, Is.EqualTo("Own text"));
        Assert.That(invasion.Mobs, Is.Not.Empty);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
