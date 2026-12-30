// <copyright file="ScrollOfEmperorDropUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Scroll of Emperor drops with a chance of 3 % while its quest is active.
/// </summary>
[PlugIn]
[Guid("A91C4E07-3B68-4D2F-8E15-C7046F9B2D83")]
public sealed class ScrollOfEmperorDropUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Scroll of Emperor drop rate";

    /// <inheritdoc />
    public override string Description => "The Scroll of Emperor drops with a chance of 3 % while its quest is active.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.ScrollOfEmperorDrop;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 23, 30, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var requirements = gameConfiguration.Monsters.SelectMany(monster => monster.Quests)
            .Where(quest => quest.Group == QuestItemDropRates.LegacyQuestGroup && quest.Number == 0)
            .SelectMany(quest => quest.RequiredItems);
        foreach (var requirement in requirements)
        {
            if (requirement.DropItemGroup is { } group)
            {
                group.Chance = QuestItemDropRates.ScrollOfEmperor;
            }
        }

        return ValueTask.CompletedTask;
    }
}
