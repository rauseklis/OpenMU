// <copyright file="InfernoHealthAndSeaWormTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.PlugIns;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the update which raises the monster health of server 1 and strengthens the Sea Worm.
/// </summary>
[TestFixture]
public class InfernoHealthAndSeaWormTest
{
    /// <summary>
    /// Tests the values after the update, also when it's applied twice.
    /// </summary>
    [Test]
    public async Task UpdateRaisesHealthAndStrengthensSeaWormAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();

        var scalerPlugIn = configuration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeof(MonsterAttributeScaler).GUID);
        if (scalerPlugIn is null)
        {
            scalerPlugIn = context.CreateNew<PlugInConfiguration>();
            scalerPlugIn.TypeId = typeof(MonsterAttributeScaler).GUID;
            configuration.PlugInConfigurations.Add(scalerPlugIn);
        }

        scalerPlugIn.SetConfiguration(new MonsterAttributeScalerConfiguration { HealthPercentage = 40f, OnlyServerId = 0, OtherServerHealthPercentage = 20f }, null);

        var update = new InfernoHealthAndSeaWormUpdatePlugIn();
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        var scaler = scalerPlugIn.GetConfiguration<MonsterAttributeScalerConfiguration>(null)!;
        Assert.That(scaler.HealthPercentage, Is.EqualTo(50f), "x500");
        Assert.That(scaler.OtherServerHealthPercentage, Is.EqualTo(20f), "x5 keeps its health");

        var worm = configuration.Monsters.Single(m => m.Number == 50);
        Assert.That((worm[Stats.MaximumHealth], worm[Stats.DefenseBase]), Is.EqualTo((38000f, 300f)));
    }
}
