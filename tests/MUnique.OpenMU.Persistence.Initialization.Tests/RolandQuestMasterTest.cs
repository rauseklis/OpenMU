// <copyright file="RolandQuestMasterTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests Roland the Quest Master and the move of the Illusion Temple entrance to the Illusion Sorcerer.
/// </summary>
[TestFixture]
internal class RolandQuestMasterTest
{
    private const short RolandNumber = 385;
    private const short SorcererNumber = 405;
    private const short DeviasNumber = 2;
    private const short ElvelandNumber = 51;

    /// <summary>
    /// A new database has both NPCs set up.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasRolandAndTheSorcererAsync()
    {
        var gameConfiguration = await CreateConfigurationAsync(new InMemoryPersistenceContextProvider()).ConfigureAwait(false);

        AssertSetUp(gameConfiguration);
    }

    /// <summary>
    /// The update turns an existing database (like the live one) into the same state, also when applied twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateReplacesMirageAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var gameConfiguration = await CreateConfigurationAsync(contextProvider).ConfigureAwait(false);

        // Back to the old state: Mirage opens the temple and also stands in Elveland, the sorcerer is nowhere.
        var roland = gameConfiguration.Monsters.Single(m => m.Number == RolandNumber);
        roland.Designation = "Mirage";
        roland.NpcWindow = NpcWindow.IllusionTemple;
        gameConfiguration.Monsters.Single(m => m.Number == SorcererNumber).NpcWindow = NpcWindow.Undefined;
        var devias = gameConfiguration.Maps.Single(m => m.Number == DeviasNumber);
        devias.MonsterSpawns.Remove(devias.MonsterSpawns.Single(s => s.MonsterDefinition?.Number == SorcererNumber));
        using var context = contextProvider.CreateNewContext();
        var elvelandSpawn = context.CreateNew<MonsterSpawnArea>();
        elvelandSpawn.MonsterDefinition = roland;
        elvelandSpawn.Quantity = 1;
        gameConfiguration.Maps.Single(m => m.Number == ElvelandNumber).MonsterSpawns.Add(elvelandSpawn);

        var update = new RolandQuestMasterUpdatePlugIn();
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);

        AssertSetUp(gameConfiguration);
    }

    private static void AssertSetUp(GameConfiguration gameConfiguration)
    {
        var roland = gameConfiguration.Monsters.Single(m => m.Number == RolandNumber);
        var sorcerer = gameConfiguration.Monsters.Single(m => m.Number == SorcererNumber);
        Assert.That(roland.Designation.ToString(), Does.StartWith("Roland the Quest Master"));
        Assert.That(roland.NpcWindow, Is.EqualTo(NpcWindow.NpcDialog));
        Assert.That(sorcerer.NpcWindow, Is.EqualTo(NpcWindow.IllusionTemple));
        Assert.That(gameConfiguration.Monsters.Where(m => m.NpcWindow == NpcWindow.IllusionTemple), Is.EqualTo(new[] { sorcerer }));
        Assert.That(SpawnMaps(gameConfiguration, RolandNumber), Is.EqualTo(new[] { DeviasNumber }));
        Assert.That(SpawnMaps(gameConfiguration, SorcererNumber), Is.EqualTo(new[] { DeviasNumber }));
    }

    private static short[] SpawnMaps(GameConfiguration gameConfiguration, short npcNumber)
    {
        return gameConfiguration.Maps
            .SelectMany(map => map.MonsterSpawns.Where(s => s.MonsterDefinition?.Number == npcNumber).Select(_ => map.Number))
            .ToArray();
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider contextProvider)
    {
        await new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
