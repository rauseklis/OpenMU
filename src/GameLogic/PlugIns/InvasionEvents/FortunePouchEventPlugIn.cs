// <copyright file="FortunePouchEventPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The Fortune Pouch event: Fortune Pouches appear at random reachable places on Lost Tower and Dungeon at the same time.
/// They walk around but never attack. A broken pouch drops its reward and doesn't come back. The event ends after its
/// duration or as soon as all pouches are broken.
/// </summary>
[PlugIn]
[Display(Name = "Fortune Pouch Event", Description = "Fortune Pouches appear on Lost Tower and Dungeon; they walk around but never attack. GM commands: /startpouch, /stoppouch.")]
[Guid("89D2EE6E-08D7-417D-B42D-D5F723898519")]
public sealed class FortunePouchEventPlugIn : KillAllInvasionPlugInBase<FortunePouchEventConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    protected override string EventName => "Fortune Pouch event";

    /// <inheritdoc />
    protected override FortunePouchEventConfiguration DefaultConfiguration => FortunePouchEventConfiguration.Default;

    /// <inheritdoc />
    public object CreateDefaultConfig() => FortunePouchEventConfiguration.Default;

    /// <inheritdoc />
    protected override BasicMonsterIntelligence CreateIntelligence(MonsterDefinition monsterDefinition) => new PassiveMonsterIntelligence();

    /// <inheritdoc />
    protected override IReadOnlyList<TimeOnly>? DefaultServerStartTimes { get; } = [new(1, 15), new(5, 15), new(9, 15), new(13, 15), new(17, 15), new(21, 15)];
}
