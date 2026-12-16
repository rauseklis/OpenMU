// <copyright file="OriginalMonsterSpawnsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sets the monster spawns of the normal maps and of the Blood Castles 1 to 7 to the ones of the original Season 6 server.
/// Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("8E3F6A21-4B9D-4C57-A2E8-6D10F5B7C934")]
public class OriginalMonsterSpawnsUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Original monster spawns";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "Sets the monsters of the normal maps and of Blood Castle 1 to 7 to the original Season 6 types, amounts and positions. Farm spots are kept.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.OriginalMonsterSpawns;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 16, 22, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
        => OriginalMonsterSpawns.ApplyAsync(context, gameConfiguration);
}
