// <copyright file="IllusionTempleDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the data of the illusion temple event.
/// </summary>
[TestFixture]
internal class IllusionTempleDataTest
{
    private const short EntranceNpcNumber = 405;
    private const short StoneStatueNumber = 380;
    private const short DeviasNumber = 2;
    private static readonly short[] TempleMapNumbers = [45, 46, 47, 48, 49, 50];

    /// <summary>
    /// The level ranges of the six temples.
    /// </summary>
    private static readonly (byte Level, short MapNumber, int MinimumLevel, int MaximumLevel, bool RequiresMasterClass)[] Temples =
    [
        (1, 45, 220, 270, false),
        (2, 46, 271, 320, false),
        (3, 47, 321, 350, false),
        (4, 48, 351, 380, false),
        (5, 49, 381, 400, false),
        (6, 50, 0, 400, true),
    ];

    /// <summary>
    /// Tests that a new season 6 database contains the illusion temple event.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseContainsEventAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var gameConfiguration = await CreateConfigurationAsync(contextProvider).ConfigureAwait(false);

        AssertEventData(gameConfiguration);
    }

    /// <summary>
    /// Tests that the update adds the illusion temple event to a database which was created before it existed
    /// (like the live database), and that applying it twice doesn't duplicate anything.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateAddsEventToExistingDatabaseAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var gameConfiguration = await CreateConfigurationAsync(contextProvider).ConfigureAwait(false);

        // Revert the database to the state before the event existed.
        foreach (var definition in gameConfiguration.MiniGameDefinitions.Where(d => d.Type == MiniGameType.IllusionTemple).ToList())
        {
            gameConfiguration.MiniGameDefinitions.Remove(definition);
        }

        foreach (var map in gameConfiguration.Maps.Where(map => TempleMapNumbers.Contains(map.Number)))
        {
            map.SafezoneMap = map;
            map.MonsterSpawns.Clear();
        }

        foreach (var monster in gameConfiguration.Monsters.Where(monster => monster.Number is >= 386 and <= 403).ToList())
        {
            gameConfiguration.Monsters.Remove(monster);
        }

        gameConfiguration.Items.Remove(gameConfiguration.Items.Single(item => item is { Group: 14, Number: 64 }));
        foreach (var effect in gameConfiguration.MagicEffects.Where(effect => effect.Number is 210 or 211).ToList())
        {
            gameConfiguration.MagicEffects.Remove(effect);
        }

        foreach (var group in gameConfiguration.DropItemGroups.Where(IsTicketPartGroup))
        {
            group.Chance = 0.01;
        }

        gameConfiguration.Monsters.Single(monster => monster.Number == EntranceNpcNumber).NpcWindow = NpcWindow.Undefined;

        var update = new AddIllusionTempleDataUpdatePlugIn();
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(contextProvider.CreateNewContext(), gameConfiguration).ConfigureAwait(false);

        AssertEventData(gameConfiguration);
    }

    /// <summary>
    /// Tests the decided default configuration of the illusion temple: the times, the experience and the reward items.
    /// </summary>
    [Test]
    public void DefaultConfiguration()
    {
        var configuration = IllusionTempleStartConfiguration.Default;

        Assert.That(configuration.Timetable, Has.Count.EqualTo(4), "4 times a day.");
        Assert.That(configuration.MinimumPlayerCount, Is.EqualTo(2));
        Assert.That(Enumerable.Range(1, 6).Select(temple => configuration.GetExperienceReward(temple)), Is.EqualTo(new long[] { 2_000_000, 4_000_000, 8_000_000, 10_000_000, 12_000_000, 15_000_000 }));
        Assert.That(configuration.MasterExperienceTemple, Is.EqualTo(6));
        Assert.That(configuration.ChaosRewardCount, Is.EqualTo(1));
        Assert.That(Enumerable.Range(1, 6).Select(configuration.GetExtraRewardCount), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
    }

    /// <summary>
    /// Tests that the extra reward items are the jewels (Bless, Soul, Life, Creation) and all fruits, without Chaos, Guardian and Gemstone,
    /// and that every one of them can go to the Jewel Bank.
    /// </summary>
    [Test]
    public void ExtraRewardItems()
    {
        var items = IllusionTempleStartConfiguration.Default.ExtraRewardItems;

        Assert.That(items.Select(item => (item.Group, item.Number, item.Level)), Is.EquivalentTo(new (byte, short, byte)[]
        {
            (14, 13, 0), (14, 14, 0), (14, 16, 0), (14, 22, 0),
            (13, 15, 0), (13, 15, 1), (13, 15, 2), (13, 15, 3), (13, 15, 4),
        }));
        Assert.That(items.Any(item => item is { Group: 12, Number: 15 }), Is.False, "No Chaos in the extra items.");
        Assert.That(items.Any(item => item is { Group: 14, Number: 31 }), Is.False, "No Guardian.");
        Assert.That(items.Any(item => item is { Group: 14, Number: 41 }), Is.False, "No Gemstone.");
        foreach (var item in items.Append(IllusionTempleRewards.JewelOfChaos))
        {
            Assert.That(JewelBank.JewelBankKinds.Find(item.Group, item.Number, item.Level), Is.Not.Null, $"{item} goes to the Jewel Bank.");
        }
    }

    private static bool IsTicketPartGroup(DropItemGroup group)
        => group.PossibleItems.Count > 0 && group.PossibleItems.All(item => item.Group == 13 && item.Number is 49 or 50);

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider contextProvider)
    {
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    private static void AssertEventData(GameConfiguration gameConfiguration)
    {
        var definitions = gameConfiguration.MiniGameDefinitions.Where(d => d.Type == MiniGameType.IllusionTemple).ToList();
        Assert.That(definitions, Has.Count.EqualTo(Temples.Length));
        foreach (var temple in Temples)
        {
            var definition = definitions.Single(d => d.GameLevel == temple.Level);
            Assert.That(definition.Entrance?.Map?.Number, Is.EqualTo(temple.MapNumber), $"Map of temple {temple.Level}");
            Assert.That(definition.MinimumCharacterLevel, Is.EqualTo(temple.MinimumLevel), $"Minimum level of temple {temple.Level}");
            Assert.That(definition.MaximumCharacterLevel, Is.EqualTo(temple.MaximumLevel), $"Maximum level of temple {temple.Level}");
            Assert.That(definition.RequiresMasterClass, Is.EqualTo(temple.RequiresMasterClass), $"Master class of temple {temple.Level}");
            Assert.That(definition.TicketItem, Is.Not.Null.And.Property(nameof(ItemDefinition.Number)).EqualTo(51), "The ticket is the Scroll of Blood.");
            Assert.That(definition.TicketItemLevel, Is.EqualTo(temple.Level));
            Assert.That(definition.Rewards, Is.Empty, "The rewards are configured at the start plug-in.");
        }

        for (short number = 386; number <= 403; number++)
        {
            Assert.That(gameConfiguration.Monsters.Count(monster => monster.Number == number), Is.EqualTo(1), $"Arena monster {number}");
        }

        foreach (var map in gameConfiguration.Maps.Where(map => TempleMapNumbers.Contains(map.Number)))
        {
            Assert.That(map.SafezoneMap?.Number, Is.EqualTo(DeviasNumber), $"Safezone of map {map.Number}");
            Assert.That(map.MonsterSpawns.Count(spawn => spawn.MonsterDefinition?.Number == StoneStatueNumber), Is.EqualTo(2), $"Statues of map {map.Number}");
            Assert.That(map.MonsterSpawns.Count(spawn => spawn.MonsterDefinition?.Number is 383 or 384), Is.EqualTo(2), $"Storages of map {map.Number}");
            Assert.That(map.MonsterSpawns.Count(spawn => spawn.MonsterDefinition?.Number is >= 386 and <= 403), Is.EqualTo(32), $"Arena monsters of map {map.Number}");
            Assert.That(map.MonsterSpawns.Any(spawn => spawn.MonsterDefinition?.Number is >= 658 and <= 668), Is.False, $"No old statues on map {map.Number}");
            Assert.That(map.MonsterSpawns.Select(spawn => spawn.GetId()).Distinct().Count(), Is.EqualTo(map.MonsterSpawns.Count), $"Unique spawns on map {map.Number}");
        }

        Assert.That(gameConfiguration.Items.Count(item => item is { Group: 14, Number: 64 }), Is.EqualTo(1), "The sacred relic.");
        Assert.That(gameConfiguration.MagicEffects.Count(effect => effect.Number == 210), Is.EqualTo(1), "Order of Protection.");
        Assert.That(gameConfiguration.MagicEffects.Count(effect => effect.Number == 211), Is.EqualTo(1), "Restraint.");
        Assert.That(gameConfiguration.Monsters.Single(monster => monster.Number == EntranceNpcNumber).NpcWindow, Is.EqualTo(NpcWindow.IllusionTemple));

        var ticketPartGroups = gameConfiguration.DropItemGroups.Where(IsTicketPartGroup).ToList();
        Assert.That(ticketPartGroups, Has.Count.EqualTo(12), "6 levels of the Old Scroll and of the Illusion Sorcerer Covenant.");
        Assert.That(ticketPartGroups.Select(group => group.Chance), Is.All.EqualTo(0.002).Within(1e-9), "The ticket parts drop with 0.2%.");
    }
}
