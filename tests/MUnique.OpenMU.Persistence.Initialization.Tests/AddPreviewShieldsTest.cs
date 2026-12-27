// <copyright file="AddPreviewShieldsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the thirteen preview shields (clones of the Skull Shield).
/// </summary>
[TestFixture]
internal class AddPreviewShieldsTest
{
    private const byte ShieldGroup = 6;
    private const byte SkullShieldNumber = 6;

    // NewNumber, Name.
    private static readonly (short NewNumber, string Name)[] Expected =
    {
        (22, "Shield 23"),
        (23, "Shield 26"),
        (24, "Shield 27"),
        (25, "Ambition Shield"),
        (26, "War 2.0 Shield"),
        (27, "Apocalypse Shield"),
        (28, "Growlance Shield"),
        (29, "Lightning Shield"),
        (30, "Alacran Shield"),
        (31, "Pluma Shield"),
        (32, "Rapide Shield"),
        (33, "Vis Shield"),
        (34, "Ghost Horse Shield"),
    };

    /// <summary>
    /// Tests that a new season 6 database has the thirteen preview shields, cloned from the Skull Shield.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasPreviewShieldsAsync()
    {
        var gameConfiguration = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var source = gameConfiguration.Items.Single(i => i.Group == ShieldGroup && i.Number == SkullShieldNumber);

        foreach (var expected in Expected)
        {
            var shield = gameConfiguration.Items.Single(i => i.Group == ShieldGroup && i.Number == expected.NewNumber);

            Assert.That(shield.Name.ToString(), Is.EqualTo(expected.Name), expected.Name);
            Assert.That(shield.DropsFromMonsters, Is.False, expected.Name);
            Assert.That(shield.Durability, Is.EqualTo(source.Durability), expected.Name);
            Assert.That(shield.Width, Is.EqualTo(source.Width), expected.Name);
            Assert.That(shield.Height, Is.EqualTo(source.Height), expected.Name);
            Assert.That(shield.QualifiedCharacters, Is.Not.Empty, expected.Name);
            Assert.That(
                shield.QualifiedCharacters.Count,
                Is.EqualTo(source.QualifiedCharacters.Count),
                expected.Name);
        }
    }

    /// <summary>
    /// Tests that the startup installer adds the preview shields once on a database that lacks them.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstallerAddsPreviewShieldsOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using (var context = contextProvider.CreateNewContext())
        {
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
            foreach (var expected in Expected)
            {
                var shield = gameConfiguration.Items.Single(i => i.Group == ShieldGroup && i.Number == expected.NewNumber);
                gameConfiguration.Items.Remove(shield);
                await context.DeleteAsync(shield).ConfigureAwait(false);
            }

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.AddPreviewShields).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await AddPreviewShieldsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await AddPreviewShieldsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        foreach (var expected in Expected)
        {
            Assert.That(
                persisted.Items.Any(i => i.Group == ShieldGroup && i.Number == expected.NewNumber),
                Is.True,
                expected.Name);
        }
    }

    private static async Task<GameConfiguration> CreateGameConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
