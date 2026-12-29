// <copyright file="SkeletonNamesHealthAndElfBuffTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the update which renames the monsters 1111 and 1113, raises the health of the x500 monsters and gives the
/// Elf Soldier buff the same values on every level.
/// </summary>
[TestFixture]
public class SkeletonNamesHealthAndElfBuffTest
{
    private const short ElfSoldierBuffNumber = 3;

    /// <summary>
    /// Tests the values after the update, also when it's applied twice.
    /// </summary>
    [Test]
    public async Task UpdateSetsNamesHealthAndElfBuffAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        await new AddElfSoldierBuffPlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var scalerPlugIn = configuration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(MonsterAttributeScaler).GUID);
        if (scalerPlugIn is null)
        {
            scalerPlugIn = context.CreateNew<PlugInConfiguration>();
            scalerPlugIn.TypeId = typeof(MonsterAttributeScaler).GUID;
            configuration.PlugInConfigurations.Add(scalerPlugIn);
        }

        scalerPlugIn.SetConfiguration(new MonsterAttributeScalerConfiguration { HealthPercentage = 20f, OnlyServerId = 0, OtherServerHealthPercentage = 20f }, null);

        var update = new SkeletonNamesHealthAndElfBuffUpdatePlugIn();
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(configuration.Monsters.Single(m => m.Number == 1111).Designation.ToString(), Is.EqualTo("Bone Crusher"));
        Assert.That(configuration.Monsters.Single(m => m.Number == 1113).Designation.ToString(), Is.EqualTo("Dark Skeleton"));

        var scaler = scalerPlugIn.GetConfiguration<MonsterAttributeScalerConfiguration>(null)!;
        Assert.That(scaler.HealthPercentage, Is.EqualTo(40f), "x500");
        Assert.That(scaler.OtherServerHealthPercentage, Is.EqualTo(20f), "x5 keeps its health");

        var buff = configuration.MagicEffects.Single(e => e.Number == ElfSoldierBuffNumber);
        Assert.That(buff.PowerUpDefinitions, Has.Count.EqualTo(2));
        foreach (var powerUp in buff.PowerUpDefinitions)
        {
            Assert.That(powerUp.Boost!.ConstantValue.Value, Is.EqualTo(50f));
            Assert.That(powerUp.Boost.RelatedValues, Is.Empty, "not by level");
        }
    }
}
