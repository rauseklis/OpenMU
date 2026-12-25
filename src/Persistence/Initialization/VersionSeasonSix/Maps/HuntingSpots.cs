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
    /// No monster group is bigger than this, anywhere in the game.
    /// </summary>
    private const int GroupSize = 7;

    /// <summary>
    /// The largest width and height (difference of the coordinates) of an area which counts as a group.
    /// </summary>
    private const int GroupAreaSize = 12;

    /// <summary>
    /// Hydra and Zaikan keep their own, long respawn time.
    /// </summary>
    private static readonly short[] SlowRespawnMonsters = [49, 59];

    /// <summary>
    /// The ordinary monsters of Icarus: Alquamos, Queen Rainer, Mega Crust, Phantom Knight, Drakan, Alpha Crust
    /// and Great Drakan. The boss, Dark Phoenix, is not one of them.
    /// </summary>
    private static readonly short[] IcarusMonsters = [69, 70, 71, 72, 73, 74, 75];

    private const int IcarusRespawnSeconds = 12;

    private const short IcarusMapNumber = 10;

    /// <summary>
    /// How many single monsters of each kind roam Icarus at most, about half of the original amount.
    /// </summary>
    private static readonly Dictionary<short, int> IcarusRoamingLimits = new()
    {
        { 69, 7 }, // Alquamos
        { 70, 6 }, // Queen Rainer
        { 71, 6 }, // Mega Crust
        { 72, 6 }, // Phantom Knight
        { 73, 3 }, // Drakan
        { 74, 3 }, // Alpha Crust
        { 75, 7 }, // Great Drakan
    };

    private const int RespawnSeconds = 10;

    private const int ClashDistance = 8;

    private const int OldSpotMinimumQuantity = 5;

    private const int GateMargin = 6;

    /// <summary>
    /// The monsters of Kalima which only live in the spots there: Aegis, Rogue Centurion, Blood Soldier,
    /// Death Angel, Death Centurion and Necron of each level. Schriker and Kundun stay as they are.
    /// </summary>
    private static readonly HashSet<short> SpotOnlyMonsters =
    [
        144, 145, 146, 147, 148, 149, // Kalima 1
        174, 175, 176, 177, 178, 179, // Kalima 2
        182, 183, 184, 185, 186, 187, // Kalima 3
        190, 191, 192, 193, 194, 195, // Kalima 4
        260, 261, 262, 263, 264, 265, // Kalima 5
        268, 269, 270, 271, 272, 273, // Kalima 6
        331, 332, 333, 334, 335, 336, // Kalima 7
    ];

    private const int TerrainHeader = 3;

    private const int TerrainLength = TerrainHeader + (256 * 256);

    /// <summary>
    /// Ordinary single monsters this many tiles around a spot are moved away, so a spot stays at its size.
    /// </summary>
    private const int ClearedMargin = 4;

    /// <summary>
    /// How far from every spot a moved monster goes at least. The second value is for places without that much room.
    /// </summary>
    private static readonly int[] NewPlaceMargins = [8, ClearedMargin + 1];

    /// <summary>
    /// Adds the hunting spots which are missing and removes the older farm spots which clash with them
    /// and moves the ordinary single monsters standing around them farther away.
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

            foreach (var roaming in map.MonsterSpawns.Where(IsRoamingSpotOnlyMonster).ToList())
            {
                map.MonsterSpawns.Remove(roaming);
                await context.DeleteAsync(roaming).ConfigureAwait(false);
            }

            if (map.Number == IcarusMapNumber)
            {
                foreach (var surplus in FindSurplus(map, IcarusRoamingLimits))
                {
                    map.MonsterSpawns.Remove(surplus);
                    await context.DeleteAsync(surplus).ConfigureAwait(false);
                }
            }

            MoveNeighboursAway(map, Parse(text));
        }

        var groups = gameConfiguration.Maps.SelectMany(m => m.MonsterSpawns).Where(IsTooBigGroup).ToList();
        foreach (var group in groups)
        {
            group.Quantity = GroupSize;
        }

        // The monsters of all spots and groups come back quickly. The respawn time belongs to the monster,
        // so it counts wherever this monster lives.
        var spotMonsters = Data.Values.SelectMany(Parse).Select(s => monsters[s.Monster])
            .Concat(gameConfiguration.Maps.SelectMany(m => m.MonsterSpawns).Where(IsGroup).Select(s => s.MonsterDefinition!))
            .Distinct()
            .Where(m => !SlowRespawnMonsters.Contains(m.Number))
            .ToList();
        foreach (var monster in spotMonsters)
        {
            monster.RespawnDelay = TimeSpan.FromSeconds(RespawnSeconds);
        }

        foreach (var number in IcarusMonsters)
        {
            if (monsters.TryGetValue(number, out var monster))
            {
                monster.RespawnDelay = TimeSpan.FromSeconds(IcarusRespawnSeconds);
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

    /// <summary>
    /// Picks the single monsters beyond the limit of their kind, evenly over the map.
    /// Running it again picks nothing.
    /// </summary>
    private static List<MonsterSpawnArea> FindSurplus(GameMapDefinition map, Dictionary<short, int> limits)
        => map.MonsterSpawns
            .Where(s => s.SpawnTrigger == SpawnTrigger.Automatic && s.X1 == s.X2 && s.Y1 == s.Y2
                        && s.MonsterDefinition is { } monster && limits.ContainsKey(monster.Number))
            .GroupBy(s => s.MonsterDefinition!.Number)
            .SelectMany(group =>
            {
                var ordered = group.OrderBy(s => s.Y1).ThenBy(s => s.X1).ToList();
                var limit = limits[group.Key];
                if (ordered.Count <= limit)
                {
                    return Enumerable.Empty<MonsterSpawnArea>();
                }

                var kept = Enumerable.Range(0, limit).Select(i => ordered[i * ordered.Count / limit]).ToHashSet();
                return ordered.Where(s => !kept.Contains(s));
            })
            .ToList();

    private static bool IsRoamingSpotOnlyMonster(MonsterSpawnArea spawn)
        => spawn.SpawnTrigger == SpawnTrigger.Automatic
           && spawn.MonsterDefinition is { } monster && SpotOnlyMonsters.Contains(monster.Number)
           && spawn.X1 == spawn.X2 && spawn.Y1 == spawn.Y2;

    private static bool IsGroup(MonsterSpawnArea spawn)
        => spawn.SpawnTrigger == SpawnTrigger.Automatic
           && spawn.MonsterDefinition?.ObjectKind == NpcObjectKind.Monster
           && spawn.Quantity >= OldSpotMinimumQuantity
           && spawn.X2 - spawn.X1 <= GroupAreaSize && spawn.Y2 - spawn.Y1 <= GroupAreaSize;

    private static bool IsTooBigGroup(MonsterSpawnArea spawn) => IsGroup(spawn) && spawn.Quantity > GroupSize;

    private static void MoveNeighboursAway(GameMapDefinition map, List<Spot> spots)
    {
        if (map.TerrainData is not { Length: >= TerrainLength } terrain)
        {
            return;
        }

        var neighbours = map.MonsterSpawns
            .Where(s => spots.Any(spot => IsOrdinaryNeighbour(s, spot)))
            .OrderBy(s => s.Y1).ThenBy(s => s.X1).ThenBy(s => s.MonsterDefinition!.Number)
            .ToList();
        foreach (var neighbour in neighbours)
        {
            var place = NewPlaceMargins.Select(margin => FindNewPlace(map, terrain, spots, neighbour, margin)).FirstOrDefault(p => p is not null);
            if (place is { } found)
            {
                (neighbour.X1, neighbour.Y1, neighbour.X2, neighbour.Y2) = (found.X, found.Y, found.X, found.Y);
            }
        }
    }

    /// <summary>
    /// Searches the nearest free tile which can be walked to from the old place and which is far enough from every spot.
    /// </summary>
    private static (byte X, byte Y)? FindNewPlace(GameMapDefinition map, byte[] terrain, List<Spot> spots, MonsterSpawnArea monster, int margin)
    {
        var start = (monster.Y1 * 256) + monster.X1;
        var visited = new HashSet<int> { start };
        var queue = new Queue<int>();
        queue.Enqueue(start);
        while (queue.TryDequeue(out var current))
        {
            var x = current % 256;
            var y = current / 256;
            if (terrain[TerrainHeader + current] == 0
                && !spots.Any(s => IsWithin(x, y, s.X1, s.Y1, s.X2, s.Y2, margin))
                && !map.ExitGates.Any(g => g.IsSpawnGate && IsWithin(x, y, g.X1, g.Y1, g.X2, g.Y2, GateMargin))
                && !map.MonsterSpawns.Any(s => s != monster && s.X1 == s.X2 && s.Y1 == s.Y2 && IsWithin(x, y, s.X1, s.Y1, s.X2, s.Y2, 1)))
            {
                return ((byte)x, (byte)y);
            }

            for (var nextY = Math.Max(0, y - 1); nextY <= Math.Min(255, y + 1); nextY++)
            {
                for (var nextX = Math.Max(0, x - 1); nextX <= Math.Min(255, x + 1); nextX++)
                {
                    var next = (nextY * 256) + nextX;
                    if ((terrain[TerrainHeader + next] & ~1) == 0 && visited.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }
        }

        return null;
    }

    private static bool IsWithin(int x, int y, int x1, int y1, int x2, int y2, int margin)
        => x >= x1 - margin && x <= x2 + margin && y >= y1 - margin && y <= y2 + margin;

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
