// <copyright file="AddDivineClawsTest.cs" company="MUnique">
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
/// Tests the Divine Claws of the Archangel (group 0, number 56).
/// </summary>
[TestFixture]
internal class AddDivineClawsTest
{
    private const byte SwordGroup = 0;
    private const short ClawNumber = 56;
    private const byte BoxGroup = 12;
    private const short RedBoxNumber = 32;

    /// <summary>
    /// Tests that a new season 6 database has the Divine Claws with the agreed stats.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasDivineClawsAsync()
    {
        var gameConfiguration = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var claw = gameConfiguration.Items.Single(i => i.Group == SwordGroup && i.Number == ClawNumber);

        Assert.That(claw.Name.ToString(), Is.EqualTo("Divine Claws of the Archangel"));
        Assert.That(claw.Durability, Is.EqualTo(100));
        Assert.That(claw.DropsFromMonsters, Is.False);
        Assert.That(claw.Skill?.Number, Is.EqualTo(270));
        // Base damage after the Archangel weapon rebalance (RebalanceArchangelWeaponsTest covers all values).
        Assert.That(GetBaseValue(claw, Stats.MinimumPhysBaseDmgByWeapon), Is.EqualTo(111f));
        Assert.That(GetBaseValue(claw, Stats.MaximumPhysBaseDmgByWeapon), Is.EqualTo(117f));
        Assert.That(GetBaseValue(claw, Stats.AttackSpeedByWeapon), Is.EqualTo(40f));
        Assert.That(GetBaseValue(claw, Stats.IsGloveWeaponEquipped), Is.EqualTo(1f));

        // No level requirement, like the other Divine Archangel weapons.
        Assert.That(claw.Requirements.Any(r => r.Attribute?.Id == Stats.Level.Id), Is.False);
        Assert.That(GetRequirement(claw, Stats.TotalStrengthRequirementValue), Is.EqualTo(224));
        Assert.That(GetRequirement(claw, Stats.TotalAgilityRequirementValue), Is.EqualTo(89));

        // Rage Fighter only: the same qualified classes as the other claw, the Phoenix Soul Star.
        var phoenixSoulStar = gameConfiguration.Items.Single(i => i.Group == SwordGroup && i.Number == 35);
        Assert.That(claw.QualifiedCharacters, Is.Not.Empty);
        Assert.That(
            claw.QualifiedCharacters.Select(c => c.Number).OrderBy(n => n),
            Is.EqualTo(phoenixSoulStar.QualifiedCharacters.Select(c => c.Number).OrderBy(n => n)));
    }

    /// <summary>
    /// Tests that the Divine Claws are among the Red Ribbon Box rewards and split the chance evenly.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task DivineClawsAreInTheRedRibbonBoxAsync()
    {
        var gameConfiguration = await CreateGameConfigurationAsync().ConfigureAwait(false);
        var claw = gameConfiguration.Items.Single(i => i.Group == SwordGroup && i.Number == ClawNumber);
        var redBox = gameConfiguration.Items.Single(i => i.Group == BoxGroup && i.Number == RedBoxNumber);
        var randomItemGroup = redBox.DropItems.Single(g => g.ItemType == SpecialItemType.RandomItem);

        Assert.That(randomItemGroup.PossibleItems, Does.Contain(claw));
        Assert.That(randomItemGroup.PossibleItems, Has.Count.EqualTo(6));
    }

    /// <summary>
    /// Tests that the startup installer adds the Divine Claws once on a database which does not have them yet.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstallerAddsDivineClawsOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using (var context = contextProvider.CreateNewContext())
        {
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
            var claw = gameConfiguration.Items.Single(i => i.Group == SwordGroup && i.Number == ClawNumber);
            var redBox = gameConfiguration.Items.Single(i => i.Group == BoxGroup && i.Number == RedBoxNumber);
            foreach (var group in redBox.DropItems.Where(g => g.PossibleItems.Contains(claw)).ToList())
            {
                group.PossibleItems.Remove(claw);
            }

            gameConfiguration.Items.Remove(claw);
            await context.DeleteAsync(claw).ConfigureAwait(false);

            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.AddDivineClaws).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await AddDivineClawsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await AddDivineClawsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var persistedClaw = persisted.Items.Single(i => i.Group == SwordGroup && i.Number == ClawNumber);
        var persistedRedBox = persisted.Items.Single(i => i.Group == BoxGroup && i.Number == RedBoxNumber);
        var persistedGroup = persistedRedBox.DropItems.Single(g => g.ItemType == SpecialItemType.RandomItem);
        Assert.That(persistedGroup.PossibleItems, Does.Contain(persistedClaw));
        Assert.That(GetBaseValue(persistedClaw, Stats.AttackSpeedByWeapon), Is.EqualTo(40f));
    }

    /// <summary>
    /// Tests that the speed update lowers a database which still has attack speed 50, and only once.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SpeedInstallerLowersSpeedOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);

        using (var context = contextProvider.CreateNewContext())
        {
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
            var claw = gameConfiguration.Items.Single(i => i.Group == SwordGroup && i.Number == ClawNumber);
            claw.BasePowerUpAttributes.Single(p => p.TargetAttribute?.Id == Stats.AttackSpeedByWeapon.Id).BaseValue = 50;
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.DivineClawsSpeed).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await DivineClawsSpeedInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await DivineClawsSpeedInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        var persistedClaw = persisted.Items.Single(i => i.Group == SwordGroup && i.Number == ClawNumber);
        Assert.That(GetBaseValue(persistedClaw, Stats.AttackSpeedByWeapon), Is.EqualTo(40f));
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

    private static int? GetRequirement(ItemDefinition item, AttributeDefinition attribute)
    {
        return item.Requirements.SingleOrDefault(r => r.Attribute?.Id == attribute.Id)?.MinimumValue;
    }
}
