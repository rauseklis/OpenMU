// <copyright file="JewelDropRateUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Ordinary monsters drop a jewel with a chance of 0.1 %.
/// </summary>
[PlugIn]
[Guid("4B1F6D28-7A93-4C5E-B0D4-2E8A9C17F365")]
public sealed class JewelDropRateUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Jewel drop rate 0.1 %";

    /// <inheritdoc />
    public override string Description => "The jewel drop group contains only jewels and has a chance of 0.1 %.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.JewelDropRate;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new VersionSeasonSix.JewelDropRate(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
