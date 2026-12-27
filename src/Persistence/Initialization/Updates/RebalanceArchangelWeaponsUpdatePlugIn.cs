// <copyright file="RebalanceArchangelWeaponsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Rebalances the six Divine and six Blessed Archangel weapons: the Divine weapons are brought down close to a
/// +5 excellent box weapon (their only remaining edge is attack speed 50), and the Blessed weapons sit one tier
/// above them at attack speed 30. Only base damage, attack speed and the staff/scepter rise are changed.
/// </summary>
[PlugIn]
[Guid("A3F8C21D-6B94-4E07-8D52-9C1B3E7A0F46")]
public sealed class RebalanceArchangelWeaponsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Rebalance Divine and Blessed Archangel weapons";

    /// <inheritdoc />
    public override string Description => "Lowers the Divine Archangel weapons to roughly a +5 excellent box weapon (keeping only their attack speed 50 edge) and sets the Blessed Archangel weapons one tier above them at attack speed 30. Only base damage, attack speed and staff/scepter rise change.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.RebalanceArchangelWeapons;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new ArchangelWeaponRebalance(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
