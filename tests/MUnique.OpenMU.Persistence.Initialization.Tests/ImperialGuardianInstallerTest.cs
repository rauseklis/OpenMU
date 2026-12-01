// <copyright file="ImperialGuardianInstallerTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests that the server start adds the imperial guardian event data to a database which doesn't have it yet, once.
/// </summary>
[TestFixture]
internal class ImperialGuardianInstallerTest
{
    /// <summary>
    /// The installer adds the seven event definitions (monday to sunday) and lets Jerint open the entrance window,
    /// and it does nothing the second time.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstaller_AddsTheEventOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using (var context = contextProvider.CreateNewContext())
        {
            // Make the database look like the live one, which was created before the event existed.
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
            foreach (var definition in gameConfiguration.MiniGameDefinitions.Where(d => d.Type == MiniGameType.ImperialGuardian).ToList())
            {
                gameConfiguration.MiniGameDefinitions.Remove(definition);
                await context.DeleteAsync(definition).ConfigureAwait(false);
            }

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.AddImperialGuardianData).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await ImperialGuardianDataInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await ImperialGuardianDataInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        Assert.That(persisted.MiniGameDefinitions.Count(d => d.Type == MiniGameType.ImperialGuardian), Is.EqualTo(7));
        Assert.That(persisted.Monsters.Single(m => m.Number == 522).NpcWindow, Is.EqualTo(NpcWindow.JerintGaionEvententry));
    }
}
