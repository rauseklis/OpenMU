// <copyright file="RemoveDeviasTestSpawnsPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Removes the standing test spawns in Devias: the Dark Skeleton (1111), Dark Reaper (1112), Dark Mage (1113) and the five
/// fallen angels (1114-1118). The monsters themselves stay: the Dark Skeleton invasion and the Icarus Phoenix invasion
/// use them, and the fallen angels also stand in the Arena. Spawns of every other map are left alone. Safe to run on a
/// database which never had these spawns and safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("983E2662-9D74-48E7-8D73-F122A927F424")]
public class RemoveDeviasTestSpawnsPlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Remove the Devias test spawns";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Removes the test spawns of the Dark Skeleton, Dark Reaper, Dark Mage and the fallen angels (1111-1118) from Devias.";

    private const byte DeviasMapNumber = 2;

    private static readonly short[] MonsterNumbers = { 1111, 1112, 1113, 1114, 1115, 1116, 1117, 1118 };

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RemoveDeviasTestSpawns;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 5, 20, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var devias = gameConfiguration.Maps.FirstOrDefault(m => m.Number == DeviasMapNumber);
        if (devias is null)
        {
            return;
        }

        var spawns = devias.MonsterSpawns
            .Where(s => s.MonsterDefinition is { } monster && MonsterNumbers.Contains(monster.Number))
            .ToList();
        foreach (var spawn in spawns)
        {
            devias.MonsterSpawns.Remove(spawn);
            await context.DeleteAsync(spawn).ConfigureAwait(false);
        }
    }
}
