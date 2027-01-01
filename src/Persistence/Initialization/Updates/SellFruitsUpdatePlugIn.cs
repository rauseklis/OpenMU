// <copyright file="SellFruitsUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Allows selling Fruits to NPC merchants again on every game server.
/// </summary>
[PlugIn]
[Guid("5B0E9C2A-71D4-4F86-9A3B-2C8E4D17F605")]
public sealed class SellFruitsUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Fruits can be sold to merchants";

    /// <inheritdoc />
    public override string Description => "Switches off the setting of the game servers which blocks selling Fruits to NPC merchants.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.SellFruits;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var server in await context.GetAsync<GameServerDefinition>().ConfigureAwait(false))
        {
            server.FruitNpcSaleDisabled = false;
        }
    }
}
