// <copyright file="BattleSetsTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.GameLogic;
using MUnique.OpenMU.GameLogic.BattleSet;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Tests the data of the Battle armor sets.
/// </summary>
[TestFixture]
internal class BattleSetsTest
{
    /// <summary>
    /// A new installation has seven sets with 33 pieces.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SevenSetsWithEqualDefenseAndRequirementsAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);
        var pieces = configuration.Items.Where(BattleSets.IsBattlePiece).ToList();

        Assert.That(pieces, Has.Count.EqualTo(33));
        foreach (var set in pieces.GroupBy(piece => piece.Number))
        {
            Assert.That(set.Count(), Is.EqualTo(BattleSets.PieceCount(set.Key)));
            var shownDefense = 0.0f;
            var pieceDefense = BattleSets.PieceCount(set.Key) == 4 ? 250 : 200;
            foreach (var definition in set)
            {
                var item = new TemporaryItem { Definition = definition, Durability = 255 };
                Assert.That(definition.PossibleItemOptions.SelectMany(o => o.PossibleOptions).Select(o => o.OptionType), Has.None.EqualTo(ItemOptionTypes.Option), definition.Name.Value);

                var requirements = definition.Requirements.Select(item.GetRequirement).Select(r => r.Value).OrderBy(v => v).ToList();
                Assert.That(requirements, Is.EqualTo(new[] { 200, 500, 500, 500 }), definition.Name.Value);

                var defense = definition.BasePowerUpAttributes.Single(a => a.TargetAttribute == GameLogic.Attributes.Stats.DefenseBase);
                Assert.That(defense.BaseValue, Is.EqualTo(pieceDefense), definition.Name.Value);
                shownDefense += defense.BaseValue;
                Assert.That(definition.MaximumItemLevel, Is.Zero, definition.Name.Value);
                Assert.That(definition.IsTradable || definition.IsDroppable || definition.IsSellableToNpc || definition.IsPersonalStoreSellable, Is.False);
                Assert.That(item.GetMaximumDurabilityOfOnePiece(), Is.EqualTo(255));
                Assert.That(definition.PossibleItemSetGroups, Is.Not.Empty);
                Assert.That(definition.PossibleItemSetGroups.Select(group => group.SetLevel), Is.All.Zero);
            }

            Assert.That(shownDefense, Is.EqualTo(1000));
        }
    }

    /// <summary>
    /// The gloves of each set give its class's attack speed, and all boots show the same moving speed.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task SpeedPerClassAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);
        var expected = new Dictionary<short, (byte Group, float Speed)>
        {
            [BattleSets.DragonNumber] = (10, 40),
            [BattleSets.LegendaryNumber] = (10, 60),
            [BattleSets.GuardianNumber] = (10, 30),
            [BattleSets.RedWingNumber] = (10, 50),
            [BattleSets.LightPlateNumber] = (10, 40),
            [BattleSets.StormCrowNumber] = (10, 50),
        };

        foreach (var set in configuration.Items.Where(BattleSets.IsBattlePiece).GroupBy(piece => piece.Number))
        {
            var speeds = set.SelectMany(piece => piece.BasePowerUpAttributes
                    .Where(a => a.TargetAttribute == GameLogic.Attributes.Stats.AttackSpeedAny)
                    .Select(a => (piece.Group, a.BaseValue)))
                .ToList();
            var wanted = expected.TryGetValue(set.Key, out var speed) ? new[] { speed } : [];
            Assert.That(speeds, Is.EqualTo(wanted), $"set {set.Key}");

            var boots = set.Single(piece => piece.Group == 11);
            Assert.That(boots.BasePowerUpAttributes.Single(a => a.TargetAttribute == GameLogic.Attributes.Stats.WalkSpeed).BaseValue, Is.EqualTo(2));
        }
    }

    /// <summary>
    /// The original sets are not changed, and running the update twice adds nothing.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task UpdateRunsOnceAsync()
    {
        var (provider, configuration) = await CreateAsync().ConfigureAwait(false);
        var items = configuration.Items.Count;
        var groups = configuration.ItemSetGroups.Count;

        using var context = provider.CreateNewContext();
        await new BattleSetsUpdatePlugIn().ApplyUpdateAsync(context, configuration).ConfigureAwait(false);

        Assert.That(configuration.Items.Count, Is.EqualTo(items));
        Assert.That(configuration.ItemSetGroups.Count, Is.EqualTo(groups));
    }

    private static async Task<(InMemoryPersistenceContextProvider Provider, GameConfiguration Configuration)> CreateAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
        return (provider, configuration);
    }
}
