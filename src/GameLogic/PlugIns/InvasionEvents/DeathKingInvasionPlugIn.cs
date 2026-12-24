// <copyright file="DeathKingInvasionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Death King invasion: one Death King and his Death Bones spawn at random places of Dungeon. Killed monsters
/// don't come back. The event ends after its duration or as soon as all of them are killed. It starts daily at the
/// configured times; a game master can also start it.
/// </summary>
[PlugIn]
[Display(Name = "Death King Invasion", Description = "A Death King and his Death Bones invade Dungeon. GM commands: /startdeathking, /stopdeathking.")]
[Guid("46939B56-F791-4ADF-B74E-7551AF2863E9")]
public sealed class DeathKingInvasionPlugIn : KillAllInvasionPlugInBase<DeathKingInvasionConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    protected override string EventName => "Death King invasion";

    /// <inheritdoc />
    protected override DeathKingInvasionConfiguration DefaultConfiguration => DeathKingInvasionConfiguration.Default;

    /// <inheritdoc />
    public object CreateDefaultConfig() => DeathKingInvasionConfiguration.Default;

    /// <inheritdoc />
    protected override IReadOnlyList<TimeOnly>? DefaultServerStartTimes { get; } = [new(17, 45), new(22, 45)];
}
