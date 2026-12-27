// <copyright file="AddPreviewShieldsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds thirteen new shield items (group 6, numbers 22-34) as clones of the Skull Shield, so their client
/// models can be looked at in game. They do not drop anywhere; stats are provisional and the ones that are
/// not kept are removed again later.
/// </summary>
[PlugIn]
[Guid("7B3C9F42-5A18-4E6D-9C21-8F0A3D7B2E64")]
public sealed class AddPreviewShieldsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Add preview shields";

    /// <inheritdoc />
    public override string Description => "Adds thirteen new shield items (group 6, numbers 22-34) as clones of the Skull Shield, so their client models can be looked at. They do not drop yet; the ones that are not kept are removed later.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddPreviewShields;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new PreviewShields(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
