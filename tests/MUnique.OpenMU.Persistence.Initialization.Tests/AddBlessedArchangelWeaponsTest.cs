// <copyright file="AddBlessedArchangelWeaponsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the six Blessed Archangel weapons (clones of the Divine weapons).
/// </summary>
[TestFixture]
internal class AddBlessedArchangelWeaponsTest
{
    private const int DarkLordClassNumber = 16;
    private const int LordEmperorClassNumber = 17;

    // NewGroup, NewNumber, SourceNumber, Name.
    private static readonly (byte Group, short NewNumber, short SourceNumber, string Name)[] Expected =
    {
        (0, 51, 19, "Blessed Divine Sword of Archangel"),
        (0, 61, 56, "Blessed Archangel's Absolute Claws"),
        (2, 25, 13, "Blessed Divine Scepter of Archangel"),
        (4, 30, 18, "Blessed Divine Crossbow of Archangel"),
        (5, 49, 10, "Blessed Divine Staff of Archangel"),
        (5, 50, 36, "Blessed Divine Stick of the Archangel"),
    };

    /// <summary>
    /// Tests that a new season 6 database has the six Blessed weapons, cloned from their Divine source.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasBlessedWeaponsAsync()
    {
        var gameConfiguration = await CreateGameConfigurationAsync().ConfigureAwait(false);

        foreach (var expected in Expected)
        {
            var blessed = gameConfiguration.Items.Single(i => i.Group == expected.Group && i.Number == expected.NewNumber);
            var source = gameConfiguration.Items.Single(i => i.Group == expected.Group && i.Number == expected.SourceNumber);

            Assert.That(blessed.Name.ToString(), Is.EqualTo(expected.Name), expected.Name);
            Assert.That(blessed.DropsFromMonsters, Is.False, expected.Name);
            Assert.That(blessed.Durability, Is.EqualTo(source.Durability), expected.Name);
            Assert.That(blessed.Skill?.Number, Is.EqualTo(source.Skill?.Number), expected.Name);

            // After the Archangel weapon rebalance the Blessed weapons sit one tier above their Divine counterparts,
            // so their base damage is higher than the (nerfed) Divine source. The exact values are checked in RebalanceArchangelWeaponsTest.
            Assert.That(
                GetBaseValue(blessed, Stats.MinimumPhysBaseDmgByWeapon),
                Is.GreaterThan(GetBaseValue(source, Stats.MinimumPhysBaseDmgByWeapon)),
                expected.Name);
            Assert.That(
                GetBaseValue(blessed, Stats.MaximumPhysBaseDmgByWeapon),
                Is.GreaterThan(GetBaseValue(source, Stats.MaximumPhysBaseDmgByWeapon)),
                expected.Name);
            Assert.That(blessed.QualifiedCharacters, Is.Not.Empty, expected.Name);
        }
    }

    /// <summary>
    /// Tests that the Blessed Sword (0, 51) is for Dark Knight and Magic Gladiator only, not Dark Lord.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task BlessedSwordExcludesDarkLordAsync()
    {
        var gameConfiguration = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var blessedSword = gameConfiguration.Items.Single(i => i.Group == 0 && i.Number == 51);

        Assert.That(
            blessedSword.QualifiedCharacters.Any(c => c.Number == DarkLordClassNumber || c.Number == LordEmperorClassNumber),
            Is.False);
    }

    /// <summary>
    /// Tests that the startup installer adds the Blessed weapons once on a database that lacks them.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstallerAddsBlessedWeaponsOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using (var context = contextProvider.CreateNewContext())
        {
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
            foreach (var expected in Expected)
            {
                var blessed = gameConfiguration.Items.Single(i => i.Group == expected.Group && i.Number == expected.NewNumber);
                gameConfiguration.Items.Remove(blessed);
                await context.DeleteAsync(blessed).ConfigureAwait(false);
            }

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.AddBlessedArchangelWeapons).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await AddBlessedArchangelWeaponsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await AddBlessedArchangelWeaponsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        foreach (var expected in Expected)
        {
            Assert.That(
                persisted.Items.Any(i => i.Group == expected.Group && i.Number == expected.NewNumber),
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

    private static float? GetBaseValue(ItemDefinition item, AttributeDefinition attribute)
    {
        return item.BasePowerUpAttributes.SingleOrDefault(p => p.TargetAttribute?.Id == attribute.Id)?.BaseValue;
    }
}
