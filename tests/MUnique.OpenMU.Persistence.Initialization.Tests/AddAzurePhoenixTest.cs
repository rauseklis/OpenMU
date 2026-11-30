// <copyright file="AddAzurePhoenixTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the update which adds the Azure Phoenix (1121), the event copy of the Dark Phoenix (77).
/// </summary>
[TestFixture]
internal class AddAzurePhoenixTest
{
    private const short DarkPhoenixNumber = 77;

    private const short AzurePhoenixNumber = 1121;

    /// <summary>
    /// The Azure Phoenix gets the values of the Dark Phoenix with twice the health and 80% of the damage, defense,
    /// attack rate and defense rate (level and resistances the same), its own name, no spawn and no drops of its own,
    /// and the update is harmless when run twice. The Dark Phoenix stays as it was.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task Update_CopiesTheDarkPhoenix_WithoutSpawnsOrDrops_AndIsRepeatableAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);
        var darkPhoenix = gameConfiguration.Monsters.Single(m => m.Number == DarkPhoenixNumber);
        var darkPhoenixValues = Values(darkPhoenix);
        var darkPhoenixDropGroups = darkPhoenix.DropItemGroups.Count;
        Assert.That(gameConfiguration.Monsters.Any(m => m.Number == AzurePhoenixNumber), Is.False, "new database");

        var plugIn = new AddAzurePhoenixPlugIn();
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        var azure = gameConfiguration.Monsters.Single(m => m.Number == AzurePhoenixNumber);
        Assert.That(azure.Designation.ToString(), Is.EqualTo("Azure Phoenix"));
        var azureValues = Values(azure);
        Assert.That(azureValues.Keys, Is.EquivalentTo(darkPhoenixValues.Keys));
        Assert.That(azureValues[Stats.MaximumHealth.Id], Is.EqualTo(darkPhoenixValues[Stats.MaximumHealth.Id] * 2).Within(0.01));
        foreach (var strength in new[] { Stats.MinimumPhysBaseDmg, Stats.MaximumPhysBaseDmg, Stats.DefenseBase, Stats.AttackRatePvm, Stats.DefenseRatePvm })
        {
            Assert.That(darkPhoenixValues.ContainsKey(strength.Id), Is.True, strength.Designation);
            Assert.That(azureValues[strength.Id], Is.EqualTo(darkPhoenixValues[strength.Id] * 0.8f).Within(0.01), strength.Designation);
        }

        foreach (var same in new[] { Stats.Level, Stats.FireResistance, Stats.IceResistance, Stats.PoisonResistance, Stats.WaterResistance })
        {
            Assert.That(azureValues[same.Id], Is.EqualTo(darkPhoenixValues[same.Id]), same.Designation);
        }
        Assert.That(azure.Attributes, Has.Count.EqualTo(darkPhoenix.Attributes.Count));
        Assert.That(azure.Attributes, Has.None.Matches<MonsterAttribute>(a => darkPhoenix.Attributes.Contains(a)), "own attribute rows");
        Assert.That(
            (azure.MoveRange, azure.AttackRange, azure.ViewRange, azure.MoveDelay, azure.AttackDelay, azure.RespawnDelay, azure.Attribute, azure.NumberOfMaximumItemDrops, azure.ObjectKind, azure.AttackSkill),
            Is.EqualTo((darkPhoenix.MoveRange, darkPhoenix.AttackRange, darkPhoenix.ViewRange, darkPhoenix.MoveDelay, darkPhoenix.AttackDelay, darkPhoenix.RespawnDelay, darkPhoenix.Attribute, darkPhoenix.NumberOfMaximumItemDrops, darkPhoenix.ObjectKind, darkPhoenix.AttackSkill)));
        Assert.That(azure.DropItemGroups, Is.Empty);
        Assert.That(gameConfiguration.DropItemGroups.Any(g => g.Monster == azure), Is.False);
        Assert.That(gameConfiguration.Maps.SelectMany(m => m.MonsterSpawns).Any(s => s.MonsterDefinition == azure), Is.False, "no spawn");

        Assert.That(Values(darkPhoenix), Is.EquivalentTo(darkPhoenixValues), "the Dark Phoenix keeps its values");
        Assert.That(darkPhoenix.DropItemGroups, Has.Count.EqualTo(darkPhoenixDropGroups));
    }

    private static Dictionary<Guid, float> Values(MonsterDefinition monster)
        => monster.Attributes.ToDictionary(a => a.AttributeDefinition!.Id, a => a.Value);

    private static async Task<(IContext Context, GameConfiguration Configuration)> CreateConfigurationAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        var context = contextProvider.CreateNewContext();
        var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (context, gameConfiguration);
    }
}
