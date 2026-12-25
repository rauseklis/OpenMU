// <copyright file="HuntingSpots.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

using System.Globalization;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// Our own hunting spots: small clusters of monsters, not too wide and not too tight, on top of
/// the original spawns of the maps.
/// </summary>
public static partial class HuntingSpots
{
    /// <summary>
    /// The numbers of the spot monsters which respawn after <see cref="RespawnSeconds"/>.
    /// The respawn time belongs to the monster, so it counts wherever this monster lives.
    /// </summary>
    private static readonly short[] FastRespawnMonsters = [0, 1, 4, 5, 6, 7, 8, 9, 10, 11, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24, 25, 34, 36, 39, 40, 41];

    private const int RespawnSeconds = 10;

    private const int ClashDistance = 8;

    private const int OldSpotMinimumQuantity = 5;

    /// <summary>
    /// Ordinary single monsters this many tiles around a spot are removed, so a spot stays at its size.
    /// </summary>
    private const int ClearedMargin = 4;

    /// <summary>
    /// Adds the hunting spots which are missing and removes the older farm spots which clash with them
    /// and the ordinary single monsters standing around them.
    /// Safe to run twice.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
    /// <returns>The task.</returns>
    public static async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var monsters = gameConfiguration.Monsters.ToDictionary(m => m.Number);
        foreach (var (mapNumber, text) in Data)
        {
            var map = gameConfiguration.Maps.FirstOrDefault(m => m.Number == mapNumber && m.Discriminator == 0);
            if (map is null)
            {
                continue;
            }

            foreach (var spot in Parse(text))
            {
                if (!monsters.TryGetValue(spot.Monster, out var monster))
                {
                    throw new InvalidOperationException($"Map {mapNumber} is missing the monster {spot.Monster} of a hunting spot.");
                }

                foreach (var old in map.MonsterSpawns.Where(s => IsClashingOldSpot(s, spot)).ToList())
                {
                    map.MonsterSpawns.Remove(old);
                    await context.DeleteAsync(old).ConfigureAwait(false);
                }

                if (map.MonsterSpawns.Any(s => IsSame(s, spot)))
                {
                    continue;
                }

                var area = context.CreateNew<MonsterSpawnArea>();
                area.GameMap = map;
                area.MonsterDefinition = monster;
                area.X1 = spot.X1;
                area.Y1 = spot.Y1;
                area.X2 = spot.X2;
                area.Y2 = spot.Y2;
                area.Quantity = spot.Quantity;
                area.Direction = Direction.Undefined;
                area.SpawnTrigger = SpawnTrigger.Automatic;
                map.MonsterSpawns.Add(area);
            }

            var spots = Parse(text);
            foreach (var neighbour in map.MonsterSpawns.Where(s => spots.Any(spot => IsOrdinaryNeighbour(s, spot))).ToList())
            {
                map.MonsterSpawns.Remove(neighbour);
                await context.DeleteAsync(neighbour).ConfigureAwait(false);
            }
        }

        foreach (var number in FastRespawnMonsters)
        {
            if (monsters.TryGetValue(number, out var monster))
            {
                monster.RespawnDelay = TimeSpan.FromSeconds(RespawnSeconds);
            }
        }
    }

    /// <summary>
    /// Determines whether the spawn is one of the hunting spots.
    /// </summary>
    /// <param name="mapNumber">The map number.</param>
    /// <param name="spawn">The spawn.</param>
    /// <returns><c>true</c> if it is a hunting spot.</returns>
    public static bool IsSpot(short mapNumber, MonsterSpawnArea spawn)
        => spawn.MonsterDefinition is not null
           && Data.TryGetValue(mapNumber, out var text)
           && Parse(text).Any(s => IsSame(spawn, s));

    /// <summary>
    /// The older farm spots put a whole group of monsters on one single tile. Such a spot gives way
    /// to a hunting spot which is at the same place.
    /// </summary>
    private static bool IsClashingOldSpot(MonsterSpawnArea spawn, Spot spot)
        => spawn.SpawnTrigger == SpawnTrigger.Automatic
           && spawn.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster
           && spawn.X1 == spawn.X2 && spawn.Y1 == spawn.Y2
           && spawn.Quantity >= OldSpotMinimumQuantity
           && Math.Abs(spawn.X1 - ((spot.X1 + spot.X2) / 2)) <= ClashDistance
           && Math.Abs(spawn.Y1 - ((spot.Y1 + spot.Y2) / 2)) <= ClashDistance;

    private static bool IsOrdinaryNeighbour(MonsterSpawnArea spawn, Spot spot)
        => spawn.SpawnTrigger == SpawnTrigger.Automatic
           && spawn.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster
           && spawn.X1 == spawn.X2 && spawn.Y1 == spawn.Y2
           && spawn.X1 >= spot.X1 - ClearedMargin && spawn.X1 <= spot.X2 + ClearedMargin
           && spawn.Y1 >= spot.Y1 - ClearedMargin && spawn.Y1 <= spot.Y2 + ClearedMargin;

    private static bool IsSame(MonsterSpawnArea spawn, Spot spot)
        => spawn.SpawnTrigger == SpawnTrigger.Automatic
           && spawn.MonsterDefinition?.Number == spot.Monster
           && spawn.X1 == spot.X1 && spawn.Y1 == spot.Y1
           && spawn.X2 == spot.X2 && spawn.Y2 == spot.Y2;

    private static List<Spot> Parse(string text)
        => text.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(entry =>
            {
                var v = entry.Split(',').Select(value => short.Parse(value, CultureInfo.InvariantCulture)).ToArray();
                return new Spot(v[0], (byte)v[1], (byte)v[2], (byte)v[3], (byte)v[4], v[5]);
            })
            .ToList();

    private sealed record Spot(short Monster, byte X1, byte Y1, byte X2, byte Y2, short Quantity);
}
