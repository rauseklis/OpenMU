// <copyright file="IcarusPhoenixFeatherOnlyTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests that the level 0 Loch's Feather has no drop source left except the Icarus Phoenix invasion.
/// </summary>
[TestFixture]
internal class IcarusPhoenixFeatherOnlyTest
{
    /// <summary>
    /// A new database has no level 0 Loch's Feather drop, but still has the Crest of Monarch drops.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabase_HasNoFeatherDrop_ButKeepsTheCrestAsync()
    {
        var (_, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);

        Assert.That(FeatherGroups(gameConfiguration), Is.Empty);
        Assert.That(gameConfiguration.DropItemGroups.Count(g => g.ItemLevel == 1 && g.PossibleItems.Any(IsFeather)), Is.AtLeast(2), "Icarus and the Doppelganger chests drop the crest.");
    }

    /// <summary>
    /// The update removes old feather groups (like the live database has) from everywhere, keeps the crest groups,
    /// and is harmless when run twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task Update_RemovesOldFeatherGroups_AndIsRepeatableAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);
        var feather = gameConfiguration.Items.First(IsFeather);
        var icarus = gameConfiguration.Maps.First(m => m.Number == 10);
        var chest = gameConfiguration.Monsters.First(m => m.DropItemGroups.Any(g => g.ItemLevel == 1 && g.PossibleItems.Any(IsFeather)));

        // The groups as the old seed created them.
        var mapGroup = context.CreateNew<DropItemGroup>();
        mapGroup.Description = "Loch's Feather";
        mapGroup.Chance = 0.001;
        mapGroup.PossibleItems.Add(feather);
        icarus.DropItemGroups.Add(mapGroup);
        gameConfiguration.DropItemGroups.Add(mapGroup);
        var chestGroup = context.CreateNew<DropItemGroup>();
        chestGroup.Description = "Chest: Loch's Feather";
        chestGroup.Chance = 0.08;
        chestGroup.Monster = chest;
        chestGroup.PossibleItems.Add(feather);
        chest.DropItemGroups.Add(chestGroup);
        gameConfiguration.DropItemGroups.Add(chestGroup);
        var crestGroupsBefore = gameConfiguration.DropItemGroups.Count(g => g.ItemLevel == 1 && g.PossibleItems.Any(IsFeather));
        Assert.That(FeatherGroups(gameConfiguration), Has.Count.EqualTo(2));

        var plugIn = new IcarusPhoenixFeatherOnlyPlugIn();
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(FeatherGroups(gameConfiguration), Is.Empty);
        Assert.That(icarus.DropItemGroups, Does.Not.Contain(mapGroup));
        Assert.That(chest.DropItemGroups, Does.Not.Contain(chestGroup));
        Assert.That(gameConfiguration.DropItemGroups.Count(g => g.ItemLevel == 1 && g.PossibleItems.Any(IsFeather)), Is.EqualTo(crestGroupsBefore), "The crest groups stay.");
    }

    /// <summary>
    /// The Dark Phoenix is not born normally: a new database has no automatic spawn of it, and the update removes the old one.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NormalPhoenixSpawn_IsGone_AndUpdateRemovesTheOldOneAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);
        var icarus = gameConfiguration.Maps.First(m => m.Number == 10);
        Assert.That(icarus.MonsterSpawns.Where(IsNormalPhoenixSpawn), Is.Empty, "new database");

        var phoenix = gameConfiguration.Monsters.First(m => m.Number == 77);
        var spawn = context.CreateNew<MonsterSpawnArea>();
        spawn.GameMap = icarus;
        spawn.MonsterDefinition = phoenix;
        spawn.Quantity = 1;
        spawn.SpawnTrigger = SpawnTrigger.Automatic;
        spawn.X1 = spawn.X2 = 34;
        spawn.Y1 = spawn.Y2 = 238;
        icarus.MonsterSpawns.Add(spawn);
        var otherSpawns = icarus.MonsterSpawns.Count - 1;

        var plugIn = new IcarusPhoenixFeatherOnlyPlugIn();
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        Assert.That(icarus.MonsterSpawns.Where(IsNormalPhoenixSpawn), Is.Empty);
        Assert.That(icarus.MonsterSpawns, Has.Count.EqualTo(otherSpawns), "other spawns stay");
        Assert.That(gameConfiguration.Monsters, Does.Contain(phoenix), "the Phoenix itself stays: the invasion spawns it");
    }

    private static bool IsNormalPhoenixSpawn(MonsterSpawnArea spawn)
        => spawn.MonsterDefinition?.Number == 77 && spawn.SpawnTrigger == SpawnTrigger.Automatic;

    private static bool IsFeather(ItemDefinition item) => item is { Group: 13, Number: 14 };

    private static List<DropItemGroup> FeatherGroups(GameConfiguration gameConfiguration)
        => gameConfiguration.DropItemGroups.Where(g => (g.ItemLevel ?? 0) == 0 && g.PossibleItems.Any(IsFeather)).ToList();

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
