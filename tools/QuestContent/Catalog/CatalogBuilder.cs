// <copyright file="CatalogBuilder.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Catalog;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.Persistence.InMemory;

/// <summary>
/// Builds the <see cref="GameCatalog"/> from the initial data of the game.
/// </summary>
public static class CatalogBuilder
{
    /// <summary>
    /// Builds the catalogue by running the data initialization in memory.
    /// </summary>
    /// <returns>The catalogue.</returns>
    public static async Task<GameCatalog> BuildAsync()
    {
        var contextProvider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(contextProvider, new NullLoggerFactory()).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = contextProvider.CreateNewContext();
        var configuration = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();

        var monsters = configuration.Monsters
            .Where(m => m.ObjectKind == NpcObjectKind.Monster)
            .Select(m => new MonsterInfo(
                m.Number,
                m.Designation.ToString() ?? string.Empty,
                (int)GetValue(m, "Level"),
                (int)GetValue(m, "Maximum Health"),
                (int)((GetValue(m, "Minimum Physical Base Damage") + GetValue(m, "Maximum Physical Base Damage")) / 2),
                (int)GetValue(m, "Base Defense"),
                (int)GetValue(m, "Attack Rate (PvM)"),
                (int)GetValue(m, "Defense Rate (PvM)")))
            .OrderBy(m => m.Number)
            .ToList();

        var spawns = configuration.Maps
            .SelectMany(map => map.MonsterSpawns
                .Where(s => s.MonsterDefinition is { ObjectKind: NpcObjectKind.Monster })
                .GroupBy(s => s.MonsterDefinition!.Number)
                .Select(g => new SpawnInfo(map.Number, map.Name, g.Key, g.Sum(s => (int)s.Quantity))))
            .OrderBy(s => s.Map)
            .ThenBy(s => s.Monster)
            .ToList();

        return new GameCatalog(monsters, spawns);
    }

    private static float GetValue(MonsterDefinition monster, string attributeName)
    {
        return monster.Attributes.FirstOrDefault(a => a.AttributeDefinition?.Designation == attributeName)?.Value ?? 0;
    }
}
