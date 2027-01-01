// <copyright file="SellFruitsInstallerTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which allows selling Fruits again.
/// </summary>
[TestFixture]
internal class SellFruitsInstallerTest
{
    /// <summary>
    /// Tests that the update switches the setting off on every game server, and is installed only once.
    /// </summary>
    [Test]
    public async Task SwitchesTheBlockOffOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(2, true).ConfigureAwait(false);
        using (var context = provider.CreateNewContext())
        {
            foreach (var server in await context.GetAsync<GameServerDefinition>().ConfigureAwait(false))
            {
                server.FruitNpcSaleDisabled = true;
            }

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.SellFruits).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await SellFruitsInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await SellFruitsInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        var servers = (await reloaded.GetAsync<GameServerDefinition>().ConfigureAwait(false)).ToList();
        Assert.That(servers, Is.Not.Empty);
        Assert.That(servers.Select(server => server.FruitNpcSaleDisabled), Is.All.False);
    }
}
