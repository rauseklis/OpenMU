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
/// Tests that the Icarus Phoenix invasion runs on both game servers.
/// </summary>
[TestFixture]
internal class IcarusPhoenixBothServersTest
{
    /// <summary>
    /// The update turns the old stored configuration (server 0 only) into both servers, keeps the other settings,
    /// and a new database has nothing to install.
    /// </summary>
    [Test]
    public async Task UpdateSwitchesToBothServersAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        Assert.That(await IcarusPhoenixBothServersInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);

        var plugInConfiguration = configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(IcarusPhoenixInvasionPlugIn).GUID);
        var live = IcarusPhoenixInvasionConfiguration.Default;
        live.GameServerIds = [0];
        live.FeatherCount = 2;
        plugInConfiguration.SetConfiguration(live, DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance);

        var update = new IcarusPhoenixBothServersUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var result = plugInConfiguration.GetConfiguration<IcarusPhoenixInvasionConfiguration>(DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance)!;
        Assert.That(result.GameServerIds, Is.Empty);
        Assert.That(result.FeatherCount, Is.EqualTo(2));
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
