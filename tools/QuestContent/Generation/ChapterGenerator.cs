// <copyright file="ChapterGenerator.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent.Generation;

using MUnique.OpenMU.QuestContent.Catalog;
using MUnique.OpenMU.QuestContent.Rules;

/// <summary>
/// Generates the quests of a chapter. The same input always gives the same chapter.
/// </summary>
public static class ChapterGenerator
{
    private const int QuestsPerMap = 10;

    // Every class can teleport to Devias from this level on, so that's where the chapter starts.
    private const int FirstQuestLevel = 20;

    private const int StoryQuests = 20;

    // The maps which the chapter starts with, in the order the owner gave.
    private static readonly string[] FirstMaps = { "Devias", "Dungeon", "Atlans", "Lost Tower", "Tarkan" };

    // The maps after them, ordered by the strength of their monsters. Maps which aren't listed have no quests: the starter maps,
    // the event maps and Land of Trials, which only castle owners can enter.
    private static readonly string[] LaterMaps = { "Aida", "Kanturu_I", "Icarus", "Karutan 1", "Karutan 2", "Vulcanus", "Kanturu_III", "LaCleon", "Swamp Of Calmness" };

    // The kill counts of the ten quests of a map, for chapter one on the x500 server. A quest for two monsters asks for this many of each.
    private static readonly int[] Counts = { 50, 75, 75, 100, 75, 75, 50, 150, 300, 50 };

    // Stat points by the position of the quest in the chapter: the long ninth quest of a map, and the gold quest.
    private static readonly Dictionary<int, int> StatPoints = new()
    {
        [8] = 25,
        [18] = 25,
        [28] = 25,
        [38] = 25,
        [48] = 50,
        [58] = 50,
        [78] = 50,
        [98] = 50,
        [118] = 50,
        [128] = 50,
        [138] = 200,
        [139] = 200,
    };

    // Valuables by the position of the quest, always once per account.
    private static readonly Dictionary<int, (string Key, int Amount)> Valuables = new()
    {
        [8] = ("JewelOfBless", 1),
        [28] = ("JewelOfSoul", 1),
        [48] = ("JewelOfBless", 2),
        [68] = ("JewelOfChaos", 1),
        [88] = ("JewelOfBless", 1),
        [108] = ("JewelOfSoul", 1),
        [128] = ("JewelOfChaos", 1),
        [139] = ("JewelOfCreation", 1),
    };

    /// <summary>
    /// Generates the quests of a chapter: one sequence of ten quests per map, from Devias to the strongest map,
    /// and inside a map from its weakest monster to its strongest, ending with the gold quest.
    /// </summary>
    /// <param name="chapter">The chapter, 1 to 50.</param>
    /// <param name="server">The server the kill counts are made for.</param>
    /// <param name="catalog">The monsters and maps.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>The quests in the order they are done.</returns>
    public static IReadOnlyList<QuestSpec> Generate(int chapter, ServerProfile server, GameCatalog catalog, ChapterRules rules)
    {
        var maps = BuildMaps(catalog);
        var steps = maps.SelectMany(PickSteps).ToList();
        var quests = new List<QuestSpec>();
        var perKind = new Dictionary<string, int>();
        for (var index = 0; index < steps.Count; index++)
        {
            var kind = KindOf(index, steps[index], maps.Count);
            var ordinal = perKind.GetValueOrDefault(kind);
            perKind[kind] = ordinal + 1;
            quests.Add(CreateQuest(chapter, index, steps.Count, kind, ordinal, steps[index], server, rules));
        }

        return quests;
    }

    // Every map opens with a story quest; the last maps also close with one, until the story is told.
    // The very last quest of the chapter is the gold quest.
    private static string KindOf(int index, MapStep step, int mapCount)
    {
        var map = index / QuestsPerMap;
        var slot = index % QuestsPerMap;
        var isLastMap = map == mapCount - 1;
        if (isLastMap && slot == QuestsPerMap - 1)
        {
            return "gold";
        }

        if (slot == 0
            || (isLastMap && slot == QuestsPerMap - 2)
            || (slot == QuestsPerMap - 1 && map >= mapCount - (StoryQuests - mapCount)))
        {
            return "story";
        }

        if (step.Monsters.Count > 1)
        {
            return "collection";
        }

        return slot == QuestsPerMap - 2 ? "challenge" : "hunting";
    }

    private static QuestSpec CreateQuest(int chapter, int index, int questCount, string kind, int ordinal, MapStep step, ServerProfile server, ChapterRules rules)
    {
        var count = KillModel.Kills(step.Count, chapter, server, rules);
        var kills = step.Monsters.Select(m => new KillSpec(m.Number, count, step.MapName)).ToList();

        // The prototype's gold quest: a party of five different classes kills the strongest monsters.
        var partySize = kind == "gold" ? 5 : 0;

        // The level of a quest is only used to scale the rewards, it doesn't limit who can take it.
        var scaleLevel = Math.Max(1.0, (index + 0.5) * 400.0 / questCount);
        var rewards = new List<RewardSpec>
        {
            new("Money", RoundTo((int)(40 * Math.Pow(scaleLevel, 1.5)), 100), null, false),
            new("Experience", RoundTo((int)(scaleLevel * scaleLevel * 8), 100), null, false),
        };
        if (StatPoints.TryGetValue(index, out var points))
        {
            rewards.Add(new RewardSpec("LevelUpPoints", points, null, false));
        }

        if (Valuables.TryGetValue(index, out var valuable))
        {
            rewards.Add(new RewardSpec("Item", valuable.Amount, valuable.Key, true));
        }

        return new QuestSpec(
            $"c{chapter:000}-{kind}-{ordinal + 1:00}",
            chapter,
            kind,
            100 + (chapter - 1),
            (3 * index) + 1,
            $"{char.ToUpperInvariant(kind[0])}{kind[1..]} {ordinal + 1}",
            FirstQuestLevel,
            0,
            index > 0,
            partySize,
            partySize,
            kills,
            Array.Empty<EventSpec>(),
            rewards);
    }

    private static int RoundTo(int value, int unit) => Math.Max(unit, (value + (unit / 2)) / unit * unit);

    /// <summary>
    /// Groups the monsters by the quest map where they are found most, the monsters of a map from the weakest to the strongest.
    /// The first maps keep their given order, the later ones follow by the typical strength of their monsters.
    /// </summary>
    private static List<MapLadder> BuildMaps(GameCatalog catalog)
    {
        var monsters = catalog.Monsters.ToDictionary(m => m.Number);
        var byMap = catalog.Spawns
            .Where(s => FirstMaps.Contains(s.MapName) || LaterMaps.Contains(s.MapName))
            .Where(s => monsters.TryGetValue(s.Monster, out var m) && m.Level > 0 && m.Health > 0)
            .GroupBy(s => s.Monster)
            .Select(g => g.OrderByDescending(s => s.Quantity).ThenBy(s => s.Map).First())
            .ToLookup(s => s.MapName, s => monsters[s.Monster]);
        var later = LaterMaps
            .Where(byMap.Contains)
            .OrderBy(name => byMap[name].Average(m => Math.Log(m.Strength)));
        return FirstMaps
            .Where(byMap.Contains)
            .Concat(later)
            .Select(name => new MapLadder(
                name,
                byMap[name]
                    .OrderBy(m => m.Strength)
                    .ThenBy(m => m.Number)
                    .Select(m => new LadderEntry(m))
                    .ToList()))
            .ToList();
    }

    /// <summary>
    /// Picks the monsters and counts of the ten quests of a map, from the weakest monster to the strongest.
    /// </summary>
    private static IEnumerable<MapStep> PickSteps(MapLadder map)
    {
        var monsters = map.Monsters.Select(e => e.Monster).ToList();
        return monsters.Count >= 7 ? PickFromManyMonsters(map.Name, monsters) : PickFromFewMonsters(map.Name, monsters);
    }

    // Six quests work through the weaker monsters, the seventh asks for two of them; the last three belong to the three strongest.
    // Few weaker monsters are asked for twice, many are paired up, so that each of them has a quest.
    private static IEnumerable<MapStep> PickFromManyMonsters(string mapName, IReadOnlyList<MonsterInfo> monsters)
    {
        const int openingQuests = 6;
        var lower = monsters.Count - 3;
        var pairs = Math.Max(0, lower - openingQuests);
        var repeats = Math.Max(0, openingQuests - lower);
        var chosen = new List<MonsterInfo[]>();
        var next = 0;
        for (var i = 0; chosen.Count < openingQuests; i++)
        {
            if (chosen.Count >= openingQuests - pairs)
            {
                chosen.Add(new[] { monsters[next], monsters[next + 1] });
                next += 2;
                continue;
            }

            chosen.Add(new[] { monsters[next] });
            if (i < repeats)
            {
                chosen.Add(new[] { monsters[next] });
            }

            next++;
        }

        chosen.Add(new[] { monsters[lower - 1], monsters[lower] });
        chosen.Add(new[] { monsters[lower] });
        chosen.Add(new[] { monsters[lower + 1] });
        chosen.Add(new[] { monsters[lower + 2] });
        return chosen.Select((c, slot) => new MapStep(mapName, c, Counts[slot]));
    }

    // With few monsters each one is asked for several times, every time clearly more of it.
    private static IEnumerable<MapStep> PickFromFewMonsters(string mapName, IReadOnlyList<MonsterInfo> monsters)
    {
        var repeat = 0;
        var previous = -1;
        for (var slot = 0; slot < QuestsPerMap; slot++)
        {
            var index = slot * monsters.Count / QuestsPerMap;
            repeat = index == previous ? repeat + 1 : 1;
            previous = index;
            yield return new MapStep(mapName, new[] { monsters[index] }, Counts[0] * repeat);
        }
    }

    private sealed record LadderEntry(MonsterInfo Monster);

    private sealed record MapLadder(string Name, IReadOnlyList<LadderEntry> Monsters);

    private sealed record MapStep(string MapName, IReadOnlyList<MonsterInfo> Monsters, int Count);
}
