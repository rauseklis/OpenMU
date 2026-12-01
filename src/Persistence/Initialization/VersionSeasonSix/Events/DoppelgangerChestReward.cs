// <copyright file="DoppelgangerChestReward.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Events;

/// <summary>
/// One reward of a doppelganger reward chest.
/// </summary>
/// <param name="Name">The name of the reward.</param>
/// <param name="Chance">The chance of a drop of the chest to be this reward.</param>
/// <param name="ItemLevel">The item level.</param>
/// <param name="Items">The possible items (group, number), of which one is chosen with an equal chance.</param>
internal sealed record DoppelgangerChestReward(string Name, double Chance, byte ItemLevel, IReadOnlyList<(byte Group, short Number)> Items);
