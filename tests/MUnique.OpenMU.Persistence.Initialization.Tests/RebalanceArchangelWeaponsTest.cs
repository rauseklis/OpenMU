// <copyright file="RebalanceArchangelWeaponsTest.cs" company="MUnique">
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
/// Tests the rebalance of the Divine and Blessed Archangel weapons.
/// </summary>
[TestFixture]
internal class RebalanceArchangelWeaponsTest
{
    // Group, Number, Min, Max, Speed, Rise (0 = no rise), IsScepter.
    private static readonly (byte Group, short Number, int Min, int Max, int Speed, int Rise, bool IsScepter)[] Expected =
    {
        (0, 19, 137, 150, 50, 0, false),
        (0, 56, 111, 117, 40, 0, false),
        (2, 13, 115, 126, 50, 40, true),
        (4, 18, 180, 203, 50, 0, false),
        (5, 10, 72, 78, 50, 60, false),
        (5, 36, 64, 66, 50, 51, false),
        (0, 51, 148, 162, 30, 0, false),
        (0, 61, 120, 126, 30, 0, false),
        (2, 25, 124, 136, 30, 50, true),
        (4, 30, 204, 224, 30, 0, false),
        (5, 49, 78, 84, 30, 63, false),
        (5, 50, 69, 71, 30, 54, false),
    };

    /// <summary>
    /// Tests that a new season 6 database already has the rebalanced weapon stats.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasRebalancedWeaponsAsync()
    {
        var gameConfiguration = await CreateGameConfigurationAsync().ConfigureAwait(false);

        foreach (var expected in Expected)
        {
            var weapon = gameConfiguration.Items.Single(i => i.Group == expected.Group && i.Number == expected.Number);

            Assert.That(GetBaseValue(weapon, Stats.MinimumPhysBaseDmgByWeapon), Is.EqualTo(expected.Min), $"min {expected.Group}:{expected.Number}");
            Assert.That(GetBaseValue(weapon, Stats.MaximumPhysBaseDmgByWeapon), Is.EqualTo(expected.Max), $"max {expected.Group}:{expected.Number}");
            Assert.That(GetBaseValue(weapon, Stats.AttackSpeedByWeapon), Is.EqualTo(expected.Speed), $"speed {expected.Group}:{expected.Number}");
            if (expected.Rise > 0)
            {
                var riseAttribute = expected.IsScepter ? Stats.ScepterRise : Stats.StaffRise;
                Assert.That(GetBaseValue(weapon, riseAttribute), Is.EqualTo(expected.Rise), $"rise {expected.Group}:{expected.Number}");
            }
        }
    }

    /// <summary>
    /// Tests that the startup installer applies the rebalance once on a database that still has the old stats.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstallerRebalancesWeaponsOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using (var context = contextProvider.CreateNewContext())
        {
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

            // Pretend the database still has the old, un-nerfed stats on one of the weapons.
            var divineSword = gameConfiguration.Items.Single(i => i.Group == 0 && i.Number == 19);
            divineSword.BasePowerUpAttributes.Single(p => p.TargetAttribute?.Id == Stats.MinimumPhysBaseDmgByWeapon.Id).BaseValue = 220;
            divineSword.BasePowerUpAttributes.Single(p => p.TargetAttribute?.Id == Stats.MaximumPhysBaseDmgByWeapon.Id).BaseValue = 230;

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.RebalanceArchangelWeapons).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await RebalanceArchangelWeaponsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await RebalanceArchangelWeaponsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var sword = persisted.Items.Single(i => i.Group == 0 && i.Number == 19);
        Assert.That(GetBaseValue(sword, Stats.MinimumPhysBaseDmgByWeapon), Is.EqualTo(137));
        Assert.That(GetBaseValue(sword, Stats.MaximumPhysBaseDmgByWeapon), Is.EqualTo(150));
    }

    private static float GetBaseValue(ItemDefinition item, AttributeDefinition attribute)
        => item.BasePowerUpAttributes.Single(p => p.TargetAttribute?.Id == attribute.Id).BaseValue;

    private static async Task<GameConfiguration> CreateGameConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
