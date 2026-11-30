// <copyright file="IcarusPhoenixFeatherOnlyPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Makes the Icarus Phoenix invasion the only source of the level 0 Loch's Feather: removes it from every drop group
/// (the Icarus drop of the Dark Phoenix, the Doppelganger reward chests, and any other group).
/// The Crest of Monarch (Loch's Feather +1) groups stay. Safe to run on a database which doesn't have the groups,
/// and safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("98CC63AD-8CCE-4975-8AA4-5328E8396EC8")]
public class IcarusPhoenixFeatherOnlyPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Loch's Feather only from the Icarus Phoenix invasion";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Removes Loch's Feather (level 0) from all drop groups and the normal Dark Phoenix spawn, so that the Icarus Phoenix invasion is the only source and the only time the Phoenix appears. Crest of Monarch drops stay.";

    private const byte FeatherGroup = 13;

    private const byte FeatherNumber = 14;

    private const short DarkPhoenixNumber = 77;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.IcarusPhoenixFeatherOnly;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 29, 20, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        await RemoveNormalPhoenixSpawnsAsync(context, gameConfiguration).ConfigureAwait(false);

        var feathers = gameConfiguration.Items.Where(i => i.Group == FeatherGroup && i.Number == FeatherNumber).ToList();
        if (feathers.Count == 0)
        {
            return;
        }

        var groups = gameConfiguration.DropItemGroups
            .Where(g => (g.ItemLevel ?? 0) == 0 && g.PossibleItems.Any(feathers.Contains))
            .ToList();
        foreach (var group in groups)
        {
            var others = group.PossibleItems.Where(i => !feathers.Contains(i)).ToList();
            if (others.Count > 0)
            {
                foreach (var feather in feathers)
                {
                    group.PossibleItems.Remove(feather);
                }

                continue;
            }

            group.PossibleItems.Clear();
            foreach (var map in gameConfiguration.Maps)
            {
                map.DropItemGroups.Remove(group);
            }

            foreach (var monster in gameConfiguration.Monsters)
            {
                monster.DropItemGroups.Remove(group);
            }

            gameConfiguration.DropItemGroups.Remove(group);
            await context.DeleteAsync(group).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The Dark Phoenix must not be born normally, only during the invasion (which spawns it itself).
    /// </summary>
    private static async ValueTask RemoveNormalPhoenixSpawnsAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var map in gameConfiguration.Maps)
        {
            var spawns = map.MonsterSpawns
                .Where(s => s.MonsterDefinition?.Number == DarkPhoenixNumber && s.SpawnTrigger == SpawnTrigger.Automatic)
                .ToList();
            foreach (var spawn in spawns)
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }
    }
}
