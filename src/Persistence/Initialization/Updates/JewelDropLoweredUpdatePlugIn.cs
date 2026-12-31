// <copyright file="JewelDropLoweredUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Ordinary monsters drop 15 % fewer jewels: a chance of 0.085 %.
/// </summary>
[PlugIn]
[Guid("E27C5A93-1D4B-4F68-9A07-83B6F2D1C540")]
public sealed class JewelDropLoweredUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Jewel drop rate 0.085 %";

    /// <inheritdoc />
    public override string Description => "The chance of the jewel drop group is 0.085 %.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.JewelDropLowered;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 22, 30, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new VersionSeasonSix.JewelDropRate(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
