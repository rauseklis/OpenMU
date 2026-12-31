// <copyright file="PetAndSealBalanceTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the pet, mount and seal balance update.
/// </summary>
[TestFixture]
public class PetAndSealBalanceTest
{
    /// <summary>
    /// Tests that the update changes the values of the items.
    /// </summary>
    [Test]
    public async Task UpdateSetsBalancedValuesAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();

        await new PetAndSealBalanceUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var demon = configuration.Items.Single(i => i.Group == 13 && i.Number == 64);
        Assert.That(demon.BasePowerUpAttributes.Single(p => p.TargetAttribute == Stats.MaximumPhysBaseDmg).BaseValue, Is.EqualTo(1.2f));
        var panda = configuration.Items.Single(i => i.Group == 13 && i.Number == 80);
        Assert.That(panda.BasePowerUpAttributes.Single(p => p.TargetAttribute == Stats.BonusExperienceRate).BaseValue, Is.EqualTo(0.2f));
        var unicorn = configuration.Items.Single(i => i.Group == 13 && i.Number == 106);
        Assert.That(unicorn.BasePowerUpAttributes.Single(p => p.TargetAttribute == Stats.MoneyAmountRate).BaseValue, Is.EqualTo(1.3f));
        var pandaRing = configuration.Items.Single(i => i.Group == 13 && i.Number == 76);
        Assert.That(pandaRing.BasePowerUpAttributes.Single(p => p.TargetAttribute == Stats.MoneyAmountRate).BaseValue, Is.EqualTo(1.2f));
        var wealth = configuration.MagicEffects.Single(e => e.Number == 41);
        Assert.That(wealth.PowerUpDefinitions.Single(p => p.TargetAttribute == Stats.ExperienceRate).Boost!.ConstantValue.Value, Is.EqualTo(1.3f));
        var quickness = configuration.MagicEffects.Single(e => e.Number == 44);
        Assert.That(quickness.PowerUpDefinitions.Single(p => p.TargetAttribute == Stats.AttackSpeedAny).Boost!.ConstantValue.Value, Is.EqualTo(20));
        var mana = configuration.MagicEffects.Single(e => e.Number == 49);
        Assert.That(mana.PowerUpDefinitions.Single(p => p.TargetAttribute == Stats.MaximumMana).Boost!.ConstantValue.Value, Is.EqualTo(500));
        var elixirStrength = configuration.MagicEffects.Single(e => e.Number == 50);
        Assert.That(elixirStrength.PowerUpDefinitions.Single(p => p.TargetAttribute == Stats.TotalStrength).Boost!.ConstantValue.Value, Is.EqualTo(100));
    }
}
