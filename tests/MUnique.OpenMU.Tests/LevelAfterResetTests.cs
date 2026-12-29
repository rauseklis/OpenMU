// <copyright file="LevelAfterResetTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Resets;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests the update which makes a character level 1 after a reset.
/// </summary>
[TestFixture]
public class LevelAfterResetTests
{
    // The reset configuration as it is stored on the live server (read-only copy, before the update).
    private const string LiveConfiguration = """
        {"$id": "", "LogOut": true, "MoveHome": true, "ResetLimit": 50, "ResetStats": true, "PointsTiers": {"$id": "", "$values": []}, "ItemCostTiers": {"$id": "", "$values": [{"$id": "", "MinimumResetCount": 6, "RequiredItemAmount": 100, "AdditionalItemAmountPerReset": 100}]}, "RequiredLevel": 400, "RequiredMoney": 1, "MoneyCostTiers": {"$id": "", "$values": [{"$id": "", "RequiredMoney": 25000000, "MinimumResetCount": 1, "MultiplyByResetCount": true}, {"$id": "", "RequiredMoney": 50000000, "MinimumResetCount": 6, "MultiplyByResetCount": false}]}, "PointsPerReset": 500, "LevelAfterReset": 10, "RequiredResetItem": null, "RequireNoEquipment": true, "ReplacePointsPerReset": true, "MultiplyPointsByResetCount": true, "PayItemCostsWithJewelBankFruits": true, "MultiplyRequiredMoneyByResetCount": true}
        """;

    /// <summary>
    /// Tests that the installer changes the stored configuration once and leaves its other values alone.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallerChangesTheStoredConfigurationOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(provider, NullLoggerFactory.Instance).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        var typeId = typeof(ResetFeaturePlugIn).GUID;

        using (var context = provider.CreateNewContext())
        {
            var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
            var plugInConfiguration = configuration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
            if (plugInConfiguration is null)
            {
                plugInConfiguration = context.CreateNew<PlugInConfiguration>();
                plugInConfiguration.TypeId = typeId;
                configuration.PlugInConfigurations.Add(plugInConfiguration);
            }

            plugInConfiguration.CustomConfiguration = LiveConfiguration;

            // Puts the database back into the state before the update, like the live database is.
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.LevelAfterReset).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await LevelAfterResetInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await LevelAfterResetInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        var result = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        var json = JsonNode.Parse(result.PlugInConfigurations.Single(c => c.TypeId == typeId).CustomConfiguration!)!.AsObject();
        Assert.That(json["LevelAfterReset"]!.GetValue<int>(), Is.EqualTo(1));
        Assert.That(json["ItemCostTiers"]!["$values"]!.AsArray(), Has.Count.EqualTo(1));
        Assert.That(json["ResetLimit"]!.GetValue<int>(), Is.EqualTo(50));
        Assert.That(json["PayItemCostsWithJewelBankFruits"]!.GetValue<bool>(), Is.True);
        Assert.That(json["MoneyCostTiers"]!["$values"]!.AsArray(), Has.Count.EqualTo(2));
    }
}
