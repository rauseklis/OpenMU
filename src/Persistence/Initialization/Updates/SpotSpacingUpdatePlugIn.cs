// <copyright file="SpotSpacingUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Moves or removes monster spots which were too close to another spot.
/// </summary>
[PlugIn]
[Display(Name = "Spot spacing", Description = "Moves monster spots which were too close to another spot.")]
[Guid("C4D1A7E2-9B36-4F0A-8D25-1E7B3A60F94C")]
public sealed class SpotSpacingUpdatePlugIn : UpdatePlugInBase
{
    // A spot spawn area is small; bigger areas are the roaming monsters of a map.
    private const int MaximumSpotSize = 6;
    private const int SearchRadius = 1;

    /// <summary>
    /// The moved spots: map number, old center and new center.
    /// </summary>
    public static readonly (short Map, int OldX, int OldY, int NewX, int NewY)[] Moves =
    [
        (7, 27, 44, 108, 22), // Bahamut (7)
        (4, 30, 17, 23, 10), // Death Knight (7)
        (6, 66, 74, 67, 74), // Sphinx Wizzard (7)
        (10, 42, 175, 48, 202), // Great Drakan (7)
        (81, 139, 141, 65, 87), // Orcus (7)
    ];

    /// <summary>
    /// The removed spots: map number and center.
    /// </summary>
    public static readonly (short Map, int X, int Y)[] Removals =
    [
        (4, 14, 57), // Death Gorgon (7)
        (7, 50, 54), // Vepar (3)
    ];

    /// <inheritdoc />
    public override string Name => "Spot spacing";

    /// <inheritdoc />
    public override string Description => "Moves monster spots which were too close to another spot.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.SpotSpacing;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        // Find all areas first, so that a moved spot isn't found again by another move.
        var moves = Moves.Select(move => (Move: move, Areas: FindAreas(gameConfiguration, move.Map, move.OldX, move.OldY))).ToList();
        var removals = Removals.SelectMany(spot => FindAreas(gameConfiguration, spot.Map, spot.X, spot.Y)).ToList();
        foreach (var (move, areas) in moves)
        {
            foreach (var area in areas)
            {
                var shiftX = move.NewX - move.OldX;
                var shiftY = move.NewY - move.OldY;
                area.X1 = (byte)(area.X1 + shiftX);
                area.X2 = (byte)(area.X2 + shiftX);
                area.Y1 = (byte)(area.Y1 + shiftY);
                area.Y2 = (byte)(area.Y2 + shiftY);
            }
        }

        foreach (var area in removals)
        {
            gameConfiguration.Maps.First(map => map.MonsterSpawns.Contains(area)).MonsterSpawns.Remove(area);
            await context.DeleteAsync(area).ConfigureAwait(false);
        }
    }

    private static List<MonsterSpawnArea> FindAreas(GameConfiguration gameConfiguration, short mapNumber, int x, int y)
        => gameConfiguration.Maps
            .Where(map => map.Number == mapNumber && map.Discriminator == 0)
            .SelectMany(map => map.MonsterSpawns)
            .Where(area => area.SpawnTrigger == SpawnTrigger.Automatic
                           && area.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster
                           && area.X2 - area.X1 <= MaximumSpotSize
                           && area.Y2 - area.Y1 <= MaximumSpotSize
                           && Math.Abs(((area.X1 + area.X2) / 2) - x) <= SearchRadius
                           && Math.Abs(((area.Y1 + area.Y2) / 2) - y) <= SearchRadius)
            .ToList();
}
