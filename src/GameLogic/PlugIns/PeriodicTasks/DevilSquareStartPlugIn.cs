// <copyright file="DevilSquareStartPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.PeriodicTasks;

using System.Runtime.InteropServices;
using MUnique.OpenMU.GameLogic.MiniGames;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// This plugin enables the start of the devil square.
/// </summary>
[PlugIn]
[Display(Name = nameof(DevilSquareStartPlugIn), Description = "Devil Square event")]
[Guid("61C61A58-211E-4D6A-9EA1-D25E0C4A47C5")]
public sealed class DevilSquareStartPlugIn : MiniGameStartBasePlugIn<DevilSquareStartConfiguration, DevilSquareGameServerState>
{
    /// <summary>
    /// Gets the key under which the strategy is getting registered.
    /// </summary>
    public override MiniGameType Key => MiniGameType.DevilSquare;

    /// <inheritdoc />
    public override object CreateDefaultConfig()
    {
        return DevilSquareStartConfiguration.Default;
    }

    /// <inheritdoc />
    protected override DevilSquareGameServerState CreateState(IGameContext gameContext)
    {
        return new DevilSquareGameServerState(gameContext);
    }

    /// <inheritdoc />
    protected override IReadOnlyList<TimeOnly>? DefaultServerStartTimes { get; } = [new(1, 0), new(3, 0), new(5, 0), new(7, 0), new(9, 0), new(11, 0), new(13, 0), new(15, 0), new(17, 0), new(19, 0), new(21, 0), new(23, 0)];
}