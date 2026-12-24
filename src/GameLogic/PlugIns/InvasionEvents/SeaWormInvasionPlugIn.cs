// <copyright file="SeaWormInvasionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Sea Worm invasion: Sea Worms spawn at random places on Atlans which can be reached on foot from the town,
/// but not inside the configured forbidden zones. Killed Sea Worms don't come back. The event ends after its duration
/// or as soon as all Sea Worms are killed. The killer of a Sea Worm gets Goblin Points.
/// </summary>
[PlugIn]
[Display(Name = "Sea Worm Invasion", Description = "Sea Worms invade Atlans; each kill gives the killer Goblin Points. GM commands: /startseaworm, /stopseaworm.")]
[Guid("C5B7E2A9-4D61-4F08-9E3B-82A6D1F47C35")]
public sealed class SeaWormInvasionPlugIn : KillAllInvasionPlugInBase<SeaWormInvasionConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    protected override string EventName => "Sea Worm invasion";

    /// <inheritdoc />
    protected override SeaWormInvasionConfiguration DefaultConfiguration => SeaWormInvasionConfiguration.Default;

    /// <inheritdoc />
    public object CreateDefaultConfig() => SeaWormInvasionConfiguration.Default;

    /// <inheritdoc />
    protected override IReadOnlyList<TimeOnly>? DefaultServerStartTimes { get; } = [new(0, 30), new(4, 30), new(8, 30), new(12, 30), new(15, 30), new(20, 30)];
}
