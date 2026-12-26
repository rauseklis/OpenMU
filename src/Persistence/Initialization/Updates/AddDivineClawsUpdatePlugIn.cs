// <copyright file="AddDivineClawsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Adds the Divine Claws of the Archangel (group 0, number 56) and makes them drop from the Red Ribbon Box.
/// </summary>
[PlugIn]
[Guid("1BF4E098-1692-4D58-B1B3-BF56CD2AD579")]
public sealed class AddDivineClawsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Add Divine Claws of the Archangel";

    /// <inheritdoc />
    public override string Description => "Adds the Divine Claws of the Archangel (Rage Fighter glove weapon, attack speed 50) and rebuilds the Red Ribbon Box so it drops with the other Archangel weapons, splitting the chance evenly.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AddDivineClaws;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 26, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // Create the item first, then rebuild the ribbon boxes so the Red box includes it.
        new DivineClaws(context, gameConfiguration).Initialize();
        new RibbonBoxRewards(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
