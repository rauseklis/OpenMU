// <copyright file="OriginalMonsterSpawns.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.Maps;

using System.Globalization;
using MUnique.OpenMU.DataModel.Configuration;

/// <summary>
/// The monster spawns of the original Season 6 server for the normal maps and the Blood Castles 1 to 7.
/// Blood Castle 8 already has its original spawns, and the other event maps spawn their monsters by their own rules.
/// </summary>
internal static partial class OriginalMonsterSpawns
{
    /// <summary>
    /// The spots of our own groups of monsters (farm spots), which are not part of the original and must stay:
    /// map, monster, x, y.
    /// </summary>
    private static readonly HashSet<(short Map, short Monster, byte X, byte Y)> OwnSpots = new()
    {
        (2, 24, 200, 84), (2, 22, 50, 42), (2, 20, 225, 200),
        (4, 36, 193, 108), (4, 41, 83, 213), (4, 40, 30, 17), (4, 40, 54, 88),
        (7, 51, 221, 88), (7, 48, 28, 170), (7, 45, 27, 44), (7, 46, 51, 66), (7, 46, 46, 65), (7, 46, 46, 69),
        (8, 60, 134, 72),
        (33, 308, 115, 17),
        (37, 351, 45, 230),
    };

    /// <summary>
    /// Original monsters which we leave out on purpose. Season 6 added the Spiders to Noria and Elvenland
    /// for its first hunting quest, and our hunting quests start in Devias.
    /// </summary>
    private static readonly HashSet<(short Map, short Monster)> LeftOut = new() { (3, 3), (51, 3) };

    /// <summary>
    /// Makes the spawns of the original monsters on the covered maps exactly the original ones.
    /// Spawns which already are right are kept, so applying it again changes nothing.
    /// NPCs, traps, event and invasion spawns, spawns of other monsters and our own farm spots are not touched.
    /// </summary>
    /// <param name="context">The persistence context.</param>
    /// <param name="gameConfiguration">The game configuration.</param>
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

            var trigger = mapNumber is >= 11 and <= 17 ? SpawnTrigger.AutomaticDuringEvent : SpawnTrigger.Automatic;
            var wanted = Parse(text);
            if (wanted.Any(spawn => !monsters.ContainsKey(spawn.Monster)))
            {
                throw new InvalidOperationException($"Map {mapNumber} is missing a monster definition of its original spawns.");
            }

            var managed = wanted.Select(spawn => spawn.Monster)
                .Concat(LeftOut.Where(entry => entry.Map == mapNumber).Select(entry => entry.Monster))
                .ToHashSet();
            var existing = map.MonsterSpawns
                .Where(s => s.SpawnTrigger == trigger && s.MonsterDefinition is { } monster && managed.Contains(monster.Number) && !IsOwnSpot(mapNumber, s))
                .ToList();

            foreach (var spawn in wanted)
            {
                var same = existing.FindIndex(s => Matches(s, spawn));
                if (same >= 0)
                {
                    existing.RemoveAt(same);
                    continue;
                }

                // A farm spot can be on the tile of an original monster, which it then already contains.
                if (map.MonsterSpawns.Any(s => s.SpawnTrigger == trigger && s.MonsterDefinition?.Number == spawn.Monster && IsOwnSpot(mapNumber, s) && s.X1 == spawn.X1 && s.Y1 == spawn.Y1 && s.X2 == spawn.X2 && s.Y2 == spawn.Y2))
                {
                    continue;
                }

                var area = context.CreateNew<MonsterSpawnArea>();
                area.GameMap = map;
                area.MonsterDefinition = monsters[spawn.Monster];
                area.X1 = spawn.X1;
                area.Y1 = spawn.Y1;
                area.X2 = spawn.X2;
                area.Y2 = spawn.Y2;
                area.Quantity = spawn.Quantity;
                area.Direction = Direction.Undefined;
                area.SpawnTrigger = trigger;
                map.MonsterSpawns.Add(area);
            }

            foreach (var obsolete in existing)
            {
                map.MonsterSpawns.Remove(obsolete);
                await context.DeleteAsync(obsolete).ConfigureAwait(false);
            }
        }
    }

    private static bool IsOwnSpot(short mapNumber, MonsterSpawnArea spawn)
        => HuntingSpots.IsSpot(mapNumber, spawn)
           || (spawn.X1 == spawn.X2 && spawn.Y1 == spawn.Y2 && OwnSpots.Contains((mapNumber, spawn.MonsterDefinition!.Number, spawn.X1, spawn.Y1)));

    private static bool Matches(MonsterSpawnArea existing, OriginalSpawn wanted)
        => existing.MonsterDefinition!.Number == wanted.Monster
           && existing.X1 == wanted.X1 && existing.Y1 == wanted.Y1
           && existing.X2 == wanted.X2 && existing.Y2 == wanted.Y2
           && existing.Quantity == wanted.Quantity;

    private static List<OriginalSpawn> Parse(string text)
        => text.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(entry =>
            {
                var values = entry.Split(',').Select(v => short.Parse(v, CultureInfo.InvariantCulture)).ToArray();
                return new OriginalSpawn(values[0], (byte)values[1], (byte)values[2], (byte)values[3], (byte)values[4], values[5]);
            })
            .ToList();

    private sealed record OriginalSpawn(short Monster, byte X1, byte Y1, byte X2, byte Y2, short Quantity);
}
