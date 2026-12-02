// <copyright file="AddSeaWormUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Gives the Sea Worm (monster 50) its drop table for the Atlans Sea Worm invasion (see <see cref="SeaWormMonster"/>),
/// replacing old drops if it has any, and adds the monster if it's missing. It has no normal spawn.
/// Running it again gives the same result.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("CC288EDB-DF24-4B02-BF67-B2CF98F00CD0")]
public class AddSeaWormUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// Gets the plugin name.
    /// </summary>
    internal const string PlugInName = "Add Sea Worm";

    /// <summary>
    /// Gets the plugin description.
    /// </summary>
    internal const string PlugInDescription = "Gives the Sea Worm (monster 50) of the Atlans Sea Worm invasion its drops: one item per kill (Star, fruit, jewel, chocolate boxes, Box of Luck, Silver Box).";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddSeaWorm;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        SeaWormMonster.AddMissing(context, gameConfiguration);
        await SeaWormMonster.ReplaceDropsAsync(context, gameConfiguration).ConfigureAwait(false);
    }
}
