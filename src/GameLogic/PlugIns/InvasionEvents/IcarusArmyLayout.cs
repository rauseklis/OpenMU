// <copyright file="IcarusArmyLayout.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

/// <summary>
/// A place of an angel in the army of the Icarus Phoenix invasion.
/// </summary>
/// <param name="X">The x coordinate.</param>
/// <param name="Y">The y coordinate.</param>
/// <param name="MonsterNumber">The number of the monster definition which stands here.</param>
public readonly record struct ArmyPosition(byte X, byte Y, short MonsterNumber);

/// <summary>
/// Lays the army of the Icarus Phoenix invasion out as a dense grid of ranks over the walkable tiles of an area.
/// </summary>
public static class IcarusArmyLayout
{
    /// <summary>
    /// Builds the army.
    /// </summary>
    /// <param name="isWalkable">Tells whether the tile (x, y) can be stood on.</param>
    /// <param name="x1">The first x coordinate of the area.</param>
    /// <param name="y1">The first y coordinate of the area; the front of the army is at the smallest y.</param>
    /// <param name="x2">The last x coordinate of the area.</param>
    /// <param name="y2">The last y coordinate of the area.</param>
    /// <param name="spacing">The distance between two angels, in tiles (2 = every second tile).</param>
    /// <param name="monsterNumbersFrontToBack">The monster numbers; the first ones stand in the front rows, the last ones in the back rows.</param>
    /// <returns>The positions of the angels.</returns>
    public static IReadOnlyList<ArmyPosition> Build(Func<int, int, bool> isWalkable, int x1, int y1, int x2, int y2, int spacing, IReadOnlyList<short> monsterNumbersFrontToBack)
    {
        if (monsterNumbersFrontToBack.Count == 0)
        {
            throw new ArgumentException("At least one monster number is required.", nameof(monsterNumbersFrontToBack));
        }

        spacing = Math.Max(1, spacing);
        var rowCount = ((y2 - y1) / spacing) + 1;
        var result = new List<ArmyPosition>();
        for (var row = 0; row < rowCount; row++)
        {
            var y = y1 + (row * spacing);
            var type = monsterNumbersFrontToBack[row * monsterNumbersFrontToBack.Count / rowCount];
            for (var x = x1; x <= x2; x += spacing)
            {
                if (isWalkable(x, y))
                {
                    result.Add(new ArmyPosition((byte)x, (byte)y, type));
                }
            }
        }

        return result;
    }

    /// <summary>
    /// Reduces the army to at most the given number of angels, spread evenly over all ranks.
    /// </summary>
    /// <param name="army">The full army.</param>
    /// <param name="maximum">The maximum number of angels.</param>
    /// <returns>The reduced army (the same list if it is small enough).</returns>
    public static IReadOnlyList<ArmyPosition> Limit(IReadOnlyList<ArmyPosition> army, int maximum)
    {
        if (maximum <= 0 || army.Count <= maximum)
        {
            return army;
        }

        var result = new List<ArmyPosition>(maximum);
        for (var i = 0; i < maximum; i++)
        {
            result.Add(army[(int)((long)i * army.Count / maximum)]);
        }

        return result;
    }
}
