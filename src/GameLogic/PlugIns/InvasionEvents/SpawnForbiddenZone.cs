// <copyright file="SpawnForbiddenZone.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// A rectangle on a map in which invasion event monsters must not spawn.
/// The rectangle is inclusive on both corners; the corners may be given in any order.
/// </summary>
public class SpawnForbiddenZone
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SpawnForbiddenZone"/> class.
    /// Required for serialization and UI binding.
    /// </summary>
    public SpawnForbiddenZone()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SpawnForbiddenZone"/> class.
    /// </summary>
    /// <param name="mapId">The map id the zone belongs to.</param>
    /// <param name="x1">One X coordinate of the rectangle.</param>
    /// <param name="y1">One Y coordinate of the rectangle.</param>
    /// <param name="x2">The other X coordinate of the rectangle.</param>
    /// <param name="y2">The other Y coordinate of the rectangle.</param>
    public SpawnForbiddenZone(ushort mapId, byte x1, byte y1, byte x2, byte y2)
    {
        this.MapId = mapId;
        this.X1 = x1;
        this.Y1 = y1;
        this.X2 = x2;
        this.Y2 = y2;
    }

    /// <summary>
    /// Gets or sets the map id the zone belongs to.
    /// </summary>
    [Required]
    public ushort MapId { get; set; }

    /// <summary>
    /// Gets or sets one X coordinate of the rectangle.
    /// </summary>
    [Range(0, 255)]
    public byte X1 { get; set; }

    /// <summary>
    /// Gets or sets one Y coordinate of the rectangle.
    /// </summary>
    [Range(0, 255)]
    public byte Y1 { get; set; }

    /// <summary>
    /// Gets or sets the other X coordinate of the rectangle.
    /// </summary>
    [Range(0, 255)]
    public byte X2 { get; set; }

    /// <summary>
    /// Gets or sets the other Y coordinate of the rectangle.
    /// </summary>
    [Range(0, 255)]
    public byte Y2 { get; set; }

    /// <summary>
    /// Determines whether the given coordinate lies inside this rectangle.
    /// </summary>
    /// <param name="x">The X coordinate.</param>
    /// <param name="y">The Y coordinate.</param>
    /// <returns><c>true</c> if the coordinate is inside the rectangle.</returns>
    public bool Contains(int x, int y)
    {
        var minX = Math.Min(this.X1, this.X2);
        var maxX = Math.Max(this.X1, this.X2);
        var minY = Math.Min(this.Y1, this.Y2);
        var maxY = Math.Max(this.Y1, this.Y2);
        return x >= minX && x <= maxX && y >= minY && y <= maxY;
    }
}
