// <copyright file="BarShopExpansionUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Items;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Expands the Lorencia bar shops: Thompson the Merchant (231) is placed next to Lumen and his stock is replaced
/// with the twelve preview shields (+0 and excellent +7). Lumen the Barmaid (255) gets the six Blessed Archangel
/// weapons (+0 and excellent +7), and her stock is repacked with the Blessed weapons at the top and the Invisible
/// set grouped at the very bottom.
/// </summary>
[PlugIn]
[Guid("B7E4D5A1-2C83-4F96-A1D0-6E9B7C4F2A18")]
public sealed class BarShopExpansionUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Lorencia bar shop expansion";

    /// <inheritdoc />
    public override string Description => "Places Thompson the Merchant next to Lumen in the Lorencia bar with the twelve preview shields (+0 and excellent +7), adds the six Blessed Archangel weapons (+0 and excellent +7) to Lumen, and groups her Invisible set at the bottom.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.BarShopExpansion;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 15, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        new BarShopExpansion(context, gameConfiguration).Initialize();
        return ValueTask.CompletedTask;
    }
}
