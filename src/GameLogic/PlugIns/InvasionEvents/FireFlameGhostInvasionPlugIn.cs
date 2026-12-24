// <copyright file="FireFlameGhostInvasionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Fire Flame Ghost invasion: Fire Flame Ghosts spawn at random reachable places on Kanturu Ruins and Aida at the
/// same time. Killed ghosts don't come back. The event ends after its duration or as soon as all ghosts are killed.
/// The killer of a ghost gets Goblin Points.
/// </summary>
[PlugIn]
[Display(Name = "Fire Flame Ghost Invasion", Description = "Fire Flame Ghosts invade Kanturu Ruins and Aida; each kill gives the killer Goblin Points. GM commands: /startghost, /stopghost.")]
[Guid("CD9541F7-8DC0-47BC-BC64-0CC9CEA13576")]
public sealed class FireFlameGhostInvasionPlugIn : KillAllInvasionPlugInBase<FireFlameGhostInvasionConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    protected override string EventName => "Fire Flame Ghost invasion";

    /// <inheritdoc />
    protected override FireFlameGhostInvasionConfiguration DefaultConfiguration => FireFlameGhostInvasionConfiguration.Default;

    /// <inheritdoc />
    public object CreateDefaultConfig() => FireFlameGhostInvasionConfiguration.Default;

    /// <inheritdoc />
    protected override IReadOnlyList<TimeOnly>? DefaultServerStartTimes { get; } = [new(11, 15), new(15, 15), new(19, 15)];
}
