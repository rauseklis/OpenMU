// <copyright file="LandOfTrialsBoloReworkUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.Items;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Applies the Land of Trials rework, the Bolo shop trim and the Erohim excellent drops to an
/// existing Season Six configuration (the live database), matching the data initializer changes:
/// halves the single-point field spawns, adds the twelve grouped camps, makes Erohim drop two
/// excellent items from the Box of Kundun+4/+5 pool, adds a 1.2 % fruit bonus to the map and
/// trims Bolo's shop to consumables only. Safe to run twice.
/// </summary>
[PlugIn]
[Guid("C7E4A9F2-1B6D-4E83-9A5C-2F8D3B0E7A14")]
public sealed class LandOfTrialsBoloReworkUpdatePlugIn : UpdatePlugInBase
{
    private const short MapNumber = 31;
    private const short LizardWarrior = 290;
    private const short FireGolem = 291;
    private const short QueenBee = 292;
    private const short PoisonGolem = 293;
    private const short AxWarrior = 294;
    private const short ErohimNumber = 295;
    private const short BoloNumber = 578;

    private static readonly short[] FieldMonsters = [LizardWarrior, FireGolem, QueenBee, PoisonGolem, AxWarrior];

    private static readonly (short Number, short Monster, byte X1, byte X2, byte Y1, byte Y2, short Quantity)[] Camps =
    [
        (700, AxWarrior, 47, 51, 48, 52, 5),
        (701, AxWarrior, 94, 98, 92, 96, 4),
        (702, LizardWarrior, 94, 98, 92, 96, 1),
        (703, LizardWarrior, 214, 218, 22, 26, 4),
        (704, AxWarrior, 214, 218, 22, 26, 1),
        (705, LizardWarrior, 131, 135, 44, 48, 5),
        (706, PoisonGolem, 222, 226, 82, 86, 5),
        (707, PoisonGolem, 151, 155, 72, 76, 5),
        (708, QueenBee, 202, 206, 208, 212, 5),
        (709, QueenBee, 187, 191, 175, 179, 5),
        (710, QueenBee, 115, 119, 138, 142, 2),
        (711, PoisonGolem, 115, 119, 138, 142, 2),
        (712, FireGolem, 115, 119, 138, 142, 1),
        (713, QueenBee, 143, 147, 210, 214, 3),
        (714, FireGolem, 143, 147, 210, 214, 2),
        (715, QueenBee, 96, 100, 195, 199, 1),
        (716, FireGolem, 96, 100, 195, 199, 4),
        (717, FireGolem, 28, 32, 176, 180, 5),
    ];

    /// <inheritdoc />
    public override string Name => "Land of Trials rework, Bolo shop, Erohim drops";

    /// <inheritdoc />
    public override string Description => "Halves the single-point Land of Trials spawns, adds twelve grouped camps, makes Erohim drop two excellent items (Box of Kundun+4/+5 pool), adds a 1.2 % fruit bonus to the map, and trims Bolo's shop to consumables.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.LandOfTrialsBoloReworkSeason6;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var map = gameConfiguration.Maps.FirstOrDefault(m => m.Number == MapNumber && m.Discriminator == 0);
        if (map is null)
        {
            return;
        }

        await this.ReworkSpawnsAsync(context, gameConfiguration, map).ConfigureAwait(false);
        this.AddErohimExcellentDrops(context, gameConfiguration);
        this.AddFruitBonus(context, gameConfiguration, map);
        await this.TrimBoloShopAsync(context, gameConfiguration).ConfigureAwait(false);
    }

    private async ValueTask ReworkSpawnsAsync(IContext context, GameConfiguration gameConfiguration, GameMapDefinition map)
    {
        var firstCampId = GuidHelper.CreateGuid<MonsterSpawnArea>(MapNumber, Camps[0].Number);
        if (map.MonsterSpawns.Any(spawn => spawn.GetId() == firstCampId))
        {
            // The camps already exist, so this update has already been applied.
            return;
        }

        // Halve the single-point spawns of each field monster (keep ceil(n/2)); Erohim is left alone.
        foreach (var number in FieldMonsters)
        {
            var singles = map.MonsterSpawns
                .Where(spawn => spawn.MonsterDefinition?.Number == number
                                && spawn.Quantity <= 1
                                && spawn.X1 == spawn.X2
                                && spawn.Y1 == spawn.Y2)
                .OrderBy(spawn => spawn.X1)
                .ThenBy(spawn => spawn.Y1)
                .ToList();
            var deleteCount = singles.Count / 2;
            foreach (var spawn in singles.Skip(singles.Count - deleteCount))
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }

        // A remaining single-point spawn provides the direction and spawn trigger for the new camps.
        var template = map.MonsterSpawns.FirstOrDefault(spawn => spawn.MonsterDefinition is { } definition && FieldMonsters.Contains(definition.Number));

        foreach (var camp in Camps)
        {
            var monster = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == camp.Monster);
            if (monster is null)
            {
                continue;
            }

            var area = context.CreateNew<MonsterSpawnArea>();
            area.SetGuid(MapNumber, camp.Number);
            area.GameMap = map;
            area.MonsterDefinition = monster;
            area.Quantity = camp.Quantity;
            area.X1 = camp.X1;
            area.X2 = camp.X2;
            area.Y1 = camp.Y1;
            area.Y2 = camp.Y2;
            if (template is not null)
            {
                area.Direction = template.Direction;
                area.SpawnTrigger = template.SpawnTrigger;
            }

            map.MonsterSpawns.Add(area);
        }
    }

    private void AddErohimExcellentDrops(IContext context, GameConfiguration gameConfiguration)
    {
        var erohim = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == ErohimNumber);
        if (erohim is null)
        {
            return;
        }

        erohim.NumberOfMaximumItemDrops = 2;

        var box = gameConfiguration.Items.First(item => item.Group == 14 && item.Number == 11);
        var pool = box.DropItems
            .Where(dropGroup => dropGroup.SourceItemLevel is 11 or 12)
            .SelectMany(dropGroup => dropGroup.PossibleItems)
            .Distinct()
            .ToList();

        for (byte i = 0; i < 2; i++)
        {
            var id = GuidHelper.CreateGuid<DropItemGroup>(ErohimNumber, (byte)(50 + i));
            var group = gameConfiguration.DropItemGroups.FirstOrDefault(g => g.GetId() == id);
            if (group is null)
            {
                group = context.CreateNew<DropItemGroup>();
                group.SetGuid(ErohimNumber, (byte)(50 + i));
                gameConfiguration.DropItemGroups.Add(group);
            }

            group.Description = "Erohim: excellent item (Box of Kundun+4/+5 pool)";
            group.Chance = 1.0;
            group.ItemType = SpecialItemType.Excellent;
            group.Monster = erohim;
            group.PossibleItems.Clear();
            foreach (var item in pool)
            {
                group.PossibleItems.Add(item);
            }

            if (!erohim.DropItemGroups.Any(existing => existing.GetId() == group.GetId()))
            {
                erohim.DropItemGroups.Add(group);
            }
        }
    }

    private void AddFruitBonus(IContext context, GameConfiguration gameConfiguration, GameMapDefinition map)
    {
        var fruit = gameConfiguration.Items.First(item => item.Group == 13 && item.Number == 15);
        for (byte level = 0; level < 5; level++)
        {
            var id = GuidHelper.CreateGuid<DropItemGroup>(MapNumber, (byte)(10 + level));
            var group = gameConfiguration.DropItemGroups.FirstOrDefault(g => g.GetId() == id);
            if (group is null)
            {
                group = context.CreateNew<DropItemGroup>();
                group.SetGuid(MapNumber, (byte)(10 + level));
                gameConfiguration.DropItemGroups.Add(group);
            }

            group.Description = "Land of Trials fruit bonus";
            group.Chance = 0.012;
            group.ItemLevel = level;
            if (group.PossibleItems.Count != 1 || group.PossibleItems.First().GetItemId() != fruit.GetItemId())
            {
                group.PossibleItems.Clear();
                group.PossibleItems.Add(fruit);
            }

            if (!map.DropItemGroups.Any(existing => existing.GetId() == group.GetId()))
            {
                map.DropItemGroups.Add(group);
            }
        }
    }

    private async ValueTask TrimBoloShopAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var bolo = gameConfiguration.Monsters.FirstOrDefault(m => m.Number == BoloNumber);
        if (bolo?.MerchantStore is not { } store)
        {
            return;
        }

        foreach (var item in store.Items.ToList())
        {
            store.Items.Remove(item);
            await context.DeleteAsync(item).ConfigureAwait(false);
        }

        var itemHelper = new ItemHelper(context, gameConfiguration);
        store.Items.Add(itemHelper.CreateItem(32, 10, 14, 1, 0)); // Town Portal Scroll
        ShopPotionStacks.AddListings(context, gameConfiguration, store, [0, 1, 2, 3, 4, 5, 6, 8]);
    }
}
