// <copyright file="ClassQuestDropsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The items of the quests Scroll of Emperor, Treasures of MU, Hero Status and Secret of the Dark Stone drop with a chance of 1 %.
/// </summary>
[PlugIn]
[Guid("5F2D8B61-C0A4-4E93-9D17-A8E3B40C6F25")]
public sealed class ClassQuestDropsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Class quest item drop rates";

    /// <inheritdoc />
    public override string Description => "The items of the quests Scroll of Emperor, Treasures of MU, Hero Status and Secret of the Dark Stone drop with a chance of 1 %.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.ClassQuestDrops;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 23, 45, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var requirements = gameConfiguration.Monsters.SelectMany(monster => monster.Quests)
            .Where(quest => quest.Group == QuestItemDropRates.LegacyQuestGroup && quest.Number <= 3)
            .SelectMany(quest => quest.RequiredItems.Select(requirement => (quest.Number, requirement.DropItemGroup)));
        foreach (var (number, group) in requirements)
        {
            if (group is not null && QuestItemDropRates.ForQuest(number) is { } chance)
            {
                group.Chance = chance;
            }
        }

        return ValueTask.CompletedTask;
    }
}
