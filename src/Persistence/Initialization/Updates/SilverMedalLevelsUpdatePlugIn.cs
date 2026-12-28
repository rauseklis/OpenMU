// <copyright file="SilverMedalLevelsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Narrows the Silver Medal drop to monsters from level 20 (the Devias Worm) to level 42 (below Atlans, which starts at 43).
/// </summary>
[PlugIn]
[Guid("9A1F4C62-7B3E-4D05-8E1A-52C6B9D30F74")]
public sealed class SilverMedalLevelsUpdatePlugIn : UpdatePlugInBase
{
    private const byte SilverMedalLevel = 5;
    private const byte OldMaximumLevel = 44;
    private const byte MinimumLevel = 20;
    private const byte MaximumLevel = 42;

    /// <inheritdoc />
    public override string Name => "Silver Medal levels";

    /// <inheritdoc />
    public override string Description => "The Silver Medal drops from monsters of level 20 to 42, instead of 1 to 44.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.SilverMedalLevels;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // Only the sources of the level range; event monsters which drop the medal themselves stay as they are.
        var sources = gameConfiguration.DropItemGroups
            .Where(group => group.ItemType == SpecialItemType.SmallBonus
                            && group.ItemLevel == SilverMedalLevel
                            && group.MaximumMonsterLevel == OldMaximumLevel
                            && group.Monster is not null)
            .ToArray();
        foreach (var group in sources)
        {
            var level = group.Monster!.Attributes.First(attribute => attribute.AttributeDefinition == Stats.Level).Value;
            if (level is >= MinimumLevel and <= MaximumLevel)
            {
                group.MinimumMonsterLevel = MinimumLevel;
                group.MaximumMonsterLevel = MaximumLevel;
                group.Description = $"Silver Medal / level {MinimumLevel}–{MaximumLevel} / {group.Monster.Designation}";
                continue;
            }

            foreach (var map in gameConfiguration.Maps)
            {
                map.DropItemGroups.Remove(group);
            }

            foreach (var monster in gameConfiguration.Monsters)
            {
                monster.DropItemGroups.Remove(group);
            }

            gameConfiguration.DropItemGroups.Remove(group);
        }

        return ValueTask.CompletedTask;
    }
}
