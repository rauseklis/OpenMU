// <copyright file="WhiteRabbitInvasionPlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;
using System.Runtime.InteropServices;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// The White Rabbit invasion: White Rabbits spawn at random places of Lorencia, Noria and Devias which can be reached
/// on foot from the town. Killed rabbits don't come back. The event ends after its duration or as soon as all
/// rabbits are killed. It starts daily at the configured times; a game master can also start it.
/// </summary>
[PlugIn]
[Display(Name = "White Rabbit Invasion", Description = "White Rabbits invade Lorencia, Noria and Devias. GM commands: /startrabbit, /stoprabbit.")]
[Guid("3E30C233-9128-4EDE-9E55-3D0B8C846052")]
public sealed class WhiteRabbitInvasionPlugIn : KillAllInvasionPlugInBase<WhiteRabbitInvasionConfiguration>, ISupportDefaultCustomConfiguration
{
    /// <inheritdoc />
    protected override string EventName => "White Rabbit invasion";

    /// <inheritdoc />
    protected override WhiteRabbitInvasionConfiguration DefaultConfiguration => WhiteRabbitInvasionConfiguration.Default;

    /// <inheritdoc />
    public object CreateDefaultConfig() => WhiteRabbitInvasionConfiguration.Default;
}
