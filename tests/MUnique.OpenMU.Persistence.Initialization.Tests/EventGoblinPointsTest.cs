// <copyright file="EventGoblinPointsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the Goblin Points of the event monsters.
/// </summary>
[TestFixture]
public class EventGoblinPointsTest
{
    /// <summary>
    /// Tests that an invasion without points gets them.
    /// </summary>
    [Test]
    public async Task InvasionGetsPointsAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;
        var typeId = typeof(GoldenInvasionPlugIn).GUID;
        var golden = configuration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (golden is null)
        {
            golden = context.CreateNew<PlugInConfiguration>();
            golden.TypeId = typeId;
            golden.IsActive = true;
            configuration.PlugInConfigurations.Add(golden);
        }

        golden.SetConfiguration(new PeriodicInvasionConfiguration(), handler);

        await new EventGoblinPointsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(golden.GetConfiguration<PeriodicInvasionConfiguration>(handler)!.GoblinPointsPerKill, Is.EqualTo(10));
    }
}
