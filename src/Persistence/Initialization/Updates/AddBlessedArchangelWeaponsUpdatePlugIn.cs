// <copyright file="AddBlessedArchangelWeaponsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the six Blessed Archangel weapons (0/51, 0/61, 2/25, 4/30, 5/49, 5/50) as new items.
/// They are clones of the Divine weapons for now (provisional stats) and do not drop anywhere.
/// </summary>
[PlugIn]
[Guid("4A7F2E61-9C3D-4B88-A1E5-2D6F8B0C4759")]
public sealed class AddBlessedArchangelWeaponsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Add Blessed Archangel weapons";

    /// <inheritdoc />
    public override string Description => "Adds the six Blessed Archangel weapons (Sword, Claws, Scepter, Crossbow, Staff, Stick) as new items, cloned from the Divine weapons. They do not drop yet; stats and looks are tuned later.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddBlessedArchangelWeapons;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 26, 18, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new BlessedArchangelWeapons(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
