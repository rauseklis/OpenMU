// <copyright file="Catalog.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Catalog;

/// <summary>
/// A monster with the values which decide how long it takes to kill it.
/// </summary>
/// <param name="Number">The monster number.</param>
/// <param name="Name">The monster name.</param>
/// <param name="Level">The monster level.</param>
/// <param name="Health">The maximum health.</param>
/// <param name="Damage">The average physical damage.</param>
/// <param name="Defense">The defense.</param>
/// <param name="AttackRate">The attack rate against players.</param>
/// <param name="DefenseRate">The defense rate against players.</param>
public record MonsterInfo(short Number, string Name, int Level, int Health, int Damage, int Defense, int AttackRate, int DefenseRate)
{
    /// <summary>
    /// Gets how strong the monster is: the geometric mean of its level and its combat stats, so that no single large number decides alone.
    /// </summary>
    public double Strength => Math.Pow(
        new[] { this.Level, this.Health, this.Damage, this.Defense, this.AttackRate, this.DefenseRate }.Aggregate(1.0, (product, value) => product * Math.Max(1, value)),
        1.0 / 6);
}

/// <summary>
/// A place where monsters of one kind spawn.
/// </summary>
/// <param name="Map">The map number.</param>
/// <param name="MapName">The map name.</param>
/// <param name="Monster">The monster number.</param>
/// <param name="Quantity">The number of monsters of this spawn.</param>
public record SpawnInfo(short Map, string MapName, short Monster, int Quantity);

/// <summary>
/// The monsters and the places where they spawn.
/// </summary>
/// <param name="Monsters">All monsters.</param>
/// <param name="Spawns">All spawns of monsters (without NPCs).</param>
public record GameCatalog(IReadOnlyList<MonsterInfo> Monsters, IReadOnlyList<SpawnInfo> Spawns);
