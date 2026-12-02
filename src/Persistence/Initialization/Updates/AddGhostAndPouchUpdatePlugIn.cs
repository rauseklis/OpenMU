// <copyright file="AddGhostAndPouchUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Fire Flame Ghost (monster 463) and the Fortune Pouch (monster 365) with their drop tables for their events
/// (see <see cref="GhostAndPouchMonsters"/>). They have no normal spawn. Running it again gives the same result.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("8EA45895-D3C4-4D8D-BDAF-A7FE68FB358D")]
public class AddGhostAndPouchUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// Gets the plugin name.
    /// </summary>
    internal const string PlugInName = "Add Fire Flame Ghost and Fortune Pouch";

    /// <summary>
    /// Gets the plugin description.
    /// </summary>
    internal const string PlugInDescription = "Adds the Fire Flame Ghost (463) and the Fortune Pouch (365) for their events, each kill drops one item of their own drop table.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddGhostAndPouch;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        GhostAndPouchMonsters.AddMissing(context, gameConfiguration);
        await GhostAndPouchMonsters.ReplaceDropsAsync(context, gameConfiguration).ConfigureAwait(false);
    }
}
