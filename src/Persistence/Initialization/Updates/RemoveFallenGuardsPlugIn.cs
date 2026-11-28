// <copyright file="RemoveFallenGuardsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the test monsters Fallen Guardian (650) and Fallen Sentinel (651) and all their spawns.
/// They were added by <see cref="AddFallenGuardsPlugIn"/> and moved by <see cref="FixFallenGuardsSpawnMapPlugIn"/>,
/// but the design is being restarted from scratch.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("B3C4D5E6-F708-491A-9C2D-3E4F5A6B7C80")]
public class RemoveFallenGuardsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Remove Fallen Guardian and Fallen Sentinel";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Removes the test monsters Fallen Guardian (650) and Fallen Sentinel (651) and all their spawns.";

    private static readonly short[] MonsterNumbers = { 650, 651 };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RemoveFallenGuards;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 28, 22, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var monsters = gameConfiguration.Monsters.Where(m => MonsterNumbers.Contains(m.Number)).ToList();
        if (monsters.Count == 0)
        {
            return;
        }

        // The spawns don't cascade on delete, so remove them first.
        foreach (var map in gameConfiguration.Maps)
        {
            var spawns = map.MonsterSpawns.Where(s => s.MonsterDefinition is { } m && monsters.Contains(m)).ToList();
            foreach (var spawn in spawns)
            {
                map.MonsterSpawns.Remove(spawn);
                await context.DeleteAsync(spawn).ConfigureAwait(false);
            }
        }

        // The monster attributes cascade on delete.
        foreach (var monster in monsters)
        {
            gameConfiguration.Monsters.Remove(monster);
            await context.DeleteAsync(monster).ConfigureAwait(false);
        }
    }
}
