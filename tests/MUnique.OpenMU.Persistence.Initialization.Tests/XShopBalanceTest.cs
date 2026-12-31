// <copyright file="XShopBalanceTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the X shop balance update.
/// </summary>
[TestFixture]
public class XShopBalanceTest
{
    /// <summary>
    /// Tests the new values of the Pet Skeleton, the Skeleton ring and the health lost per hit.
    /// </summary>
    [Test]
    public async Task UpdateSetsNewValuesAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();

        await new PetAndSealBalanceUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await new XShopBalanceUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var skeleton = configuration.Items.Single(i => i.Group == 13 && i.Number == 123);
        float Value(AttributeSystem.AttributeDefinition attribute)
            => skeleton.BasePowerUpAttributes.Single(p => p.TargetAttribute == attribute).BaseValue;

        Assert.That(Value(Stats.MinimumPhysBaseDmg), Is.EqualTo(1f));
        Assert.That(Value(Stats.MaximumPhysBaseDmg), Is.EqualTo(1f));
        Assert.That(Value(Stats.MinimumWizBaseDmg), Is.EqualTo(1f));
        Assert.That(Value(Stats.MaximumWizBaseDmg), Is.EqualTo(1f));
        Assert.That(Value(Stats.MinimumCurseBaseDmg), Is.EqualTo(1f));
        Assert.That(Value(Stats.MaximumCurseBaseDmg), Is.EqualTo(1f));
        Assert.That(Value(Stats.AttackSpeedAny), Is.EqualTo(10f));
        Assert.That(Value(Stats.BonusExperienceRate), Is.EqualTo(0.1f));

        float Item(byte group, short number, AttributeSystem.AttributeDefinition attribute)
            => configuration.Items.Single(i => i.Group == group && i.Number == number).BasePowerUpAttributes.Single(p => p.TargetAttribute == attribute).BaseValue;

        Assert.That(Item(13, 122, Stats.ExcellentDamageChance), Is.EqualTo(0.05f));
        Assert.That(Item(13, 1, Stats.HealthLossAfterHit), Is.EqualTo(2f));
        Assert.That(Item(13, 64, Stats.HealthLossAfterHit), Is.EqualTo(3f));
        Assert.That(Item(13, 30, Stats.HealthLossAfterHit), Is.EqualTo(3f));
        Assert.That(Item(12, 49, Stats.HealthLossAfterHit), Is.EqualTo(3f));
        Assert.That(Item(12, 40, Stats.HealthLossAfterHit), Is.EqualTo(5f));
        Assert.That(Item(12, 50, Stats.HealthLossAfterHit), Is.EqualTo(5f));
        Assert.That(Item(12, 36, Stats.HealthLossAfterHit), Is.EqualTo(5f));
    }
}
