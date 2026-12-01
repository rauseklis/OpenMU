// <copyright file="DoppelgangerChestRewardsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the rewards of the doppelganger reward chests, as agreed on 2026-12-01.
/// </summary>
[TestFixture]
internal class DoppelgangerChestRewardsTest
{
    private const short InterimChestNumber = 541;
    private const short FinalChestNumber = 542;

    /// <summary>
    /// The agreed rewards of one drop of the interim chest: (name, chance, item group, item number, item level).
    /// </summary>
    private static readonly (string Name, double Chance, byte Group, short Number, byte Level)[] InterimRewards =
    [
        ("Box of Heaven", 0.30, 14, 11, 7),
        ("Firecracker", 0.25, 14, 11, 2),
        ("Star of Sacred Birth", 0.20, 14, 11, 1),
        ("Jewel", 0.20, 14, 13, 0),
        ("Cherry Blossom Play-Box", 0.05, 14, 84, 0),
    ];

    /// <summary>
    /// The agreed rewards of one drop of the final chest: (name, chance, item group, item number, item level).
    /// </summary>
    private static readonly (string Name, double Chance, byte Group, short Number, byte Level)[] FinalRewards =
    [
        ("Jewel", 0.46, 14, 13, 0),
        ("Box of Kundun +1", 0.0833, 14, 11, 8),
        ("Box of Kundun +2", 0.0833, 14, 11, 9),
        ("Box of Kundun +3", 0.0834, 14, 11, 10),
        ("Box of Heaven", 0.20, 14, 11, 7),
        ("Cherry Blossom Play-Box", 0.05, 14, 84, 0),
        ("Silver Box", 0.03, 14, 124, 0),
        ("Golden Box", 0.01, 14, 123, 0),
    ];

    /// <summary>
    /// A new database has the agreed chest rewards.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabase_HasTheAgreedChestRewardsAsync()
    {
        var (_, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);

        AssertChest(gameConfiguration, InterimChestNumber, 1, InterimRewards);
        AssertChest(gameConfiguration, FinalChestNumber, 5, FinalRewards);
    }

    /// <summary>
    /// The update replaces the old jewel and Crest of Monarch drops (as the live database has them) and is harmless when run twice.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task Update_ReplacesTheOldDrops_AndIsRepeatableAsync()
    {
        var (context, gameConfiguration) = await CreateConfigurationAsync().ConfigureAwait(false);
        await MakeChestsLikeLiveAsync(context, gameConfiguration).ConfigureAwait(false);

        var plugIn = new DoppelgangerChestRewardsUpdatePlugIn();
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);
        await plugIn.ApplyUpdateAsync(context, gameConfiguration).ConfigureAwait(false);

        AssertChest(gameConfiguration, InterimChestNumber, 1, InterimRewards);
        AssertChest(gameConfiguration, FinalChestNumber, 5, FinalRewards);
        Assert.That(gameConfiguration.DropItemGroups.Count(g => ((string)g.Description).Contains("Compensation Box", StringComparison.Ordinal)), Is.EqualTo(InterimRewards.Length + FinalRewards.Length), "No old group stays behind.");
    }

    /// <summary>
    /// The server start installs the new rewards once.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task StartupInstaller_ReplacesTheRewardsOnceAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        var dataInitialization = new VersionSeasonSix.DataInitialization(contextProvider, new NullLoggerFactory());
        await dataInitialization.CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using (var context = contextProvider.CreateNewContext())
        {
            var gameConfiguration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
            await MakeChestsLikeLiveAsync(context, gameConfiguration).ConfigureAwait(false);
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.DoppelgangerChestRewards).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await DoppelgangerChestRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.True);
        Assert.That(await DoppelgangerChestRewardsInstaller.ApplyIfNeededAsync(contextProvider).ConfigureAwait(false), Is.False);

        using var reloaded = contextProvider.CreateNewContext();
        var persisted = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        AssertChest(persisted, InterimChestNumber, 1, InterimRewards);
        AssertChest(persisted, FinalChestNumber, 5, FinalRewards);
    }

    private static void AssertChest(GameConfiguration gameConfiguration, short chestNumber, int expectedDrops, (string Name, double Chance, byte Group, short Number, byte Level)[] expectedRewards)
    {
        var chest = gameConfiguration.Monsters.Single(m => m.Number == chestNumber);
        Assert.That(chest.ObjectKind, Is.EqualTo(NpcObjectKind.Destructible));
        Assert.That(chest.NumberOfMaximumItemDrops, Is.EqualTo(expectedDrops), $"{chest.Designation}: number of drops");
        Assert.That(chest.DropItemGroups.Sum(g => g.Chance), Is.EqualTo(1.0).Within(1e-9), $"{chest.Designation}: every drop is one reward. Groups: {string.Join("; ", chest.DropItemGroups.Select(g => $"{g.Description} {g.Chance} {g.ItemType}"))}");
        Assert.That(chest.DropItemGroups.SelectMany(g => g.PossibleItems).Any(i => i.Group == 13 && i.Number == 14), Is.False, $"{chest.Designation}: no Crest of Monarch");
        Assert.That(chest.DropItemGroups, Has.Count.EqualTo(expectedRewards.Length));
        foreach (var (name, chance, group, number, level) in expectedRewards)
        {
            var dropGroup = chest.DropItemGroups.SingleOrDefault(g => g.Description == $"{chest.Designation}: {name}");
            Assert.That(dropGroup, Is.Not.Null, $"{chest.Designation}: {name}");
            Assert.That(dropGroup!.Chance, Is.EqualTo(chance).Within(1e-9), $"{chest.Designation}: {name} chance");
            Assert.That(dropGroup.ItemLevel ?? 0, Is.EqualTo(level), $"{chest.Designation}: {name} level");
            Assert.That(dropGroup.PossibleItems.Any(i => i.Group == group && i.Number == number), Is.True, $"{chest.Designation}: {name} item");
            Assert.That(gameConfiguration.DropItemGroups, Does.Contain(dropGroup));
        }

        var jewels = chest.DropItemGroups.Single(g => ((string)g.Description).EndsWith(": Jewel", StringComparison.Ordinal)).PossibleItems;
        Assert.That(jewels.Select(i => (i.Group, i.Number)), Is.EquivalentTo(new (byte, short)[] { (12, 15), (14, 13), (14, 14), (14, 16), (14, 22) }), "Chaos, Bless, Soul, Life and Creation");
    }

    /// <summary>
    /// Puts the chest drops back to what the live database has: a guaranteed jewel (interim chest, 2 drops),
    /// or a 90% jewel (final chest, 5 drops), and a 2% Crest of Monarch.
    /// </summary>
    private static async Task MakeChestsLikeLiveAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await MakeChestLikeLiveAsync(context, gameConfiguration, InterimChestNumber, 1.0, 2).ConfigureAwait(false);
        await MakeChestLikeLiveAsync(context, gameConfiguration, FinalChestNumber, 0.9, 5).ConfigureAwait(false);
    }

    private static async Task MakeChestLikeLiveAsync(IContext context, GameConfiguration gameConfiguration, short chestNumber, double jewelChance, int drops)
    {
        var chest = gameConfiguration.Monsters.Single(m => m.Number == chestNumber);
        foreach (var group in chest.DropItemGroups.ToList())
        {
            chest.DropItemGroups.Remove(group);
            gameConfiguration.DropItemGroups.Remove(group);
            await context.DeleteAsync(group).ConfigureAwait(false);
        }

        chest.NumberOfMaximumItemDrops = drops;
        AddOldGroup(context, gameConfiguration, chest, "Jewel", jewelChance, 0, (12, 15), (14, 13), (14, 14), (14, 16), (14, 22));
        AddOldGroup(context, gameConfiguration, chest, "Crest of Monarch", 0.02, 1, (13, 14));
    }

    private static void AddOldGroup(IContext context, GameConfiguration gameConfiguration, MonsterDefinition chest, string name, double chance, byte level, params (byte Group, short Number)[] items)
    {
        var group = context.CreateNew<DropItemGroup>();
        group.Description = $"{chest.Designation}: {name}";
        group.Chance = chance;
        group.ItemLevel = level;
        group.Monster = chest;
        foreach (var (itemGroup, itemNumber) in items)
        {
            group.PossibleItems.Add(gameConfiguration.Items.First(i => i.Group == itemGroup && i.Number == itemNumber));
        }

        chest.DropItemGroups.Add(group);
        gameConfiguration.DropItemGroups.Add(group);
    }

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
