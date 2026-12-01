// <copyright file="GhostAndPouchDataTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the Fire Flame Ghost (463) and the Fortune Pouch (365): their values and their drop tables of exactly one item per kill.
/// </summary>
[TestFixture]
internal class GhostAndPouchDataTest
{
    private const short Ghost = 463;
    private const short Pouch = 365;

    /// <summary>
    /// Tests that a new database contains both monsters with their values and drops, and no normal spawn of them.
    /// </summary>
    [Test]
    public async Task NewDatabaseContainsBothMonstersAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        AssertMonsters(configuration);
        Assert.That(configuration.Maps.SelectMany(m => m.MonsterSpawns).Any(s => s.MonsterDefinition?.Number is Ghost or Pouch), Is.False, "Only the events spawn them.");
    }

    /// <summary>
    /// Tests that the update adds both monsters with their drops to a database which doesn't have them, once.
    /// </summary>
    [Test]
    public async Task UpdateAddsBothMonstersOnceAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        foreach (var monster in configuration.Monsters.Where(m => m.Number is Ghost or Pouch).ToList())
        {
            foreach (var group in monster.DropItemGroups.ToList())
            {
                configuration.DropItemGroups.Remove(group);
            }

            configuration.Monsters.Remove(monster);
        }

        var update = new AddGhostAndPouchUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        AssertMonsters(configuration);
        Assert.That(update.IsMandatory, Is.True);
    }

    /// <summary>
    /// Tests that the installer does nothing on a new database, which has the update installed already.
    /// </summary>
    [Test]
    public async Task InstallerDoesNothingOnANewDatabaseAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);

        Assert.That(await AddGhostAndPouchInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);
    }

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }

    private static void AssertMonsters(GameConfiguration configuration)
    {
        var ghost = configuration.Monsters.Single(m => m.Number == Ghost);
        Assert.That((string)ghost.Designation, Is.EqualTo("Fire Flame Ghost"));
        Assert.That((ghost[Stats.Level], ghost[Stats.MaximumHealth], ghost[Stats.MinimumPhysBaseDmg], ghost[Stats.MaximumPhysBaseDmg], ghost[Stats.DefenseBase], ghost[Stats.AttackRatePvm], ghost[Stats.DefenseRatePvm]), Is.EqualTo((110f, 80000f, 400f, 450f, 400f, 1500f, 1200f)));
        AssertCompleteTable(ghost, configuration);
        AssertGroup(ghost, "Cherry Blossom Play-Box", 0.10, 0, "Cherry Blossom Play-Box");
        AssertGroup(ghost, "Jewel", 0.20, 0, "Jewel of Bless", "Jewel of Soul", "Jewel of Life", "Jewel of Chaos", "Jewel of Creation", "Gemstone");
        AssertGroup(ghost, "Pink Chocolate Box", 0.12, 0, "Pink Chocolate Box");
        AssertGroup(ghost, "Blood Castle, Devil Square or Kalima Ticket (1 use)", 0.10, 0, "Blood Castle Ticket", "Devil Square Ticket", "Kalima Ticket");
        AssertGroup(ghost, "Jewel of Harmony", 0.08, 0, "Jewel of Harmony");
        AssertGroup(ghost, "Blue Chocolate Box", 0.07, 0, "Blue Chocolate Box");
        AssertGroup(ghost, "Silver Box", 0.05, 0, "Silver Box");
        AssertGroup(ghost, "Golden Box", 0.01, 0, "Golden Box");
        AssertGroup(ghost, "Packed Jewel of Bless, Soul or Life (x10)", 0.01, 0, "Packed Jewel of Bless", "Packed Jewel of Soul", "Packed Jewel of Life");
        AssertGroup(ghost, "Packed Gemstone (x10)", 0.01, 0, "Packed Gemstone");
        var fruits = ghost.DropItemGroups.Where(g => ((string)g.Description).Contains("Fruit", StringComparison.Ordinal)).ToList();
        Assert.That(fruits.Select(g => g.ItemLevel).OrderBy(l => l), Is.EqualTo(new byte?[] { 0, 1, 2, 3, 4 }));
        Assert.That(fruits.All(g => g.Chance is 0.05 && g.PossibleItems.Single().Name == "Fruits"), Is.True);

        var pouch = configuration.Monsters.Single(m => m.Number == Pouch);
        Assert.That((string)pouch.Designation, Is.EqualTo("Fortune Pouch"));
        Assert.That((pouch[Stats.MaximumHealth], pouch[Stats.MaximumPhysBaseDmg]), Is.EqualTo((25000f, 0f)));
        AssertCompleteTable(pouch, configuration);
        Assert.That(pouch.DropItemGroups, Has.Count.EqualTo(5));
        AssertGroup(pouch, "Jewel of Bless", 0.20, 0, "Jewel of Bless");
        AssertGroup(pouch, "Jewel of Soul", 0.20, 0, "Jewel of Soul");
        AssertGroup(pouch, "Jewel of Life", 0.20, 0, "Jewel of Life");
        AssertGroup(pouch, "Jewel of Chaos", 0.20, 0, "Jewel of Chaos");
        AssertGroup(pouch, "Cherry Blossom Play-Box", 0.20, 0, "Cherry Blossom Play-Box");
    }

    private static void AssertCompleteTable(MonsterDefinition monster, GameConfiguration configuration)
    {
        Assert.That(monster.NumberOfMaximumItemDrops, Is.EqualTo(1));
        Assert.That(DefaultDropGenerator.HasCompleteOwnDropTable(monster), Is.True, "Exactly one item per kill, no zen, no bonus.");
        Assert.That(monster.DropItemGroups.Sum(g => g.Chance), Is.EqualTo(1.0).Within(1e-9));
        Assert.That(monster.DropItemGroups.All(g => g.Monster == monster && configuration.DropItemGroups.Contains(g)), Is.True);
    }

    private static void AssertGroup(MonsterDefinition monster, string name, double chance, byte level, params string[] itemNames)
    {
        var group = monster.DropItemGroups.Single(g => (string)g.Description == $"{(string)monster.Designation}: {name}");
        Assert.That(group.Chance, Is.EqualTo(chance).Within(1e-9), name);
        Assert.That(group.ItemLevel, Is.EqualTo(level), name);
        Assert.That(group.PossibleItems.Select(i => (string)i.Name).OrderBy(n => n), Is.EqualTo(itemNames.OrderBy(n => n)), name);
    }
}
