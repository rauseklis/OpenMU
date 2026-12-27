// <copyright file="MoveThompsonNextToLumenUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Moves Thompson the Merchant (231) in the Lorencia bar from his first spot (near Raymond) to right next to
/// Lumen the Barmaid at (124,135). The bar shop expansion already placed and stocked him, so this only repositions him.
/// </summary>
[PlugIn]
[Guid("C3F7A2E9-5B41-4D86-9A20-7E1C8B4F3D62")]
public sealed class MoveThompsonNextToLumenUpdatePlugIn : UpdatePlugInBase
{
    private const short ThompsonNpcNumber = 231;
    private const byte TargetX = 124;
    private const byte TargetY = 135;

    /// <inheritdoc />
    public override string Name => "Move Thompson next to Lumen";

    /// <inheritdoc />
    public override string Description => "Moves Thompson the Merchant in the Lorencia bar to stand right next to Lumen the Barmaid.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.MoveThompsonNextToLumen;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 27, 21, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var lorencia = gameConfiguration.Maps.FirstOrDefault(map => map.Number == Lorencia.Number);
        if (lorencia is not null)
        {
            foreach (var spawn in lorencia.MonsterSpawns.Where(spawn => spawn.MonsterDefinition?.Number == ThompsonNpcNumber))
            {
                spawn.X1 = TargetX;
                spawn.X2 = TargetX;
                spawn.Y1 = TargetY;
                spawn.Y2 = TargetY;
            }
        }

        return ValueTask.CompletedTask;
    }
}
