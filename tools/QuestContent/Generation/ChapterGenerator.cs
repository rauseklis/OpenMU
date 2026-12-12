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
    // The kind of the quests in the order they are done; the gold quest comes last.
    private static readonly string[] Pattern = BuildPattern();

    private static readonly string[] ExcludedMapWords = { "Castle", "Square", "Temple", "Kalima", "Crywolf", "Doppelganger", "Market", "Arena", "Siege", "Test", "Fortress", "Boss", "Event", "Imperial", "Refuge", "Barracks" };

    // Stat points per quest: chain, step (0-based), points. Ordinary quests give 25 to 100, milestones more.
    private static readonly Dictionary<(string, int), int> StatPoints = new()
    {
        [("story", 3)] = 25,
        [("story", 8)] = 100,
        [("story", 13)] = 50,
        [("story", 19)] = 200,
        [("hunting", 2)] = 25,
        [("hunting", 7)] = 25,
        [("hunting", 11)] = 25,
        [("collection", 3)] = 25,
        [("collection", 6)] = 50,
        [("challenge", 2)] = 25,
        [("challenge", 5)] = 50,
        [("gold", 0)] = 200,
    };

    // Valuables per quest, always once per account.
    private static readonly Dictionary<(string, int), (string Key, int Amount)> Valuables = new()
    {
        [("story", 3)] = ("JewelOfBless", 1),
        [("story", 8)] = ("JewelOfSoul", 1),
        [("story", 13)] = ("JewelOfBless", 2),
        [("story", 19)] = ("JewelOfChaos", 1),
        [("hunting", 11)] = ("JewelOfBless", 1),
        [("collection", 6)] = ("JewelOfSoul", 1),
        [("challenge", 5)] = ("JewelOfChaos", 1),
        [("gold", 0)] = ("JewelOfCreation", 1),
    };

    /// <summary>
    /// Generates the quests of a chapter: one sequence which walks through the maps from the weakest one to the strongest,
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
        var steps = PickSteps(maps, Pattern.Length);
        var quests = new List<QuestSpec>();
        var perKind = new Dictionary<string, int>();
        for (var index = 0; index < Pattern.Length; index++)
        {
            var kind = Pattern[index];
            var ordinal = perKind.GetValueOrDefault(kind);
            perKind[kind] = ordinal + 1;
            quests.Add(CreateQuest(chapter, index, kind, ordinal, steps[index], server, rules));
        }

        quests.Add(CreateQuest(chapter, Pattern.Length, "gold", 0, new MapStep(maps[^1], maps[^1].Monsters.Count - 1), server, rules));
        return quests;
    }

    private static string[] BuildPattern()
    {
        var kinds = new List<string>();
        for (var block = 0; block < 7; block++)
        {
            kinds.AddRange(new[] { "story", "hunting", "story", "challenge", "story", "hunting", "collection" });
        }

        // 21 story quests and 7 collections become 20 and 8.
        kinds[^5] = "collection";
        return kinds.ToArray();
    }

    private static QuestSpec CreateQuest(int chapter, int index, string kind, int ordinal, MapStep step, ServerProfile server, ChapterRules rules)
    {
        var minutes = KillModel.TargetMinutes(chapter, index, Pattern.Length);
        var entry = step.Map.Monsters[step.MonsterIndex];
        var kills = new List<KillSpec>();
        var partySize = 0;
        var distinct = 0;
        var total = KillModel.Kills(minutes, rules.KillsPerMinute, server, rules);
        switch (kind)
        {
            case "story":
            {
                var isBoss = (ordinal + 1) % 5 == 0;
                kills.Add(new KillSpec(entry.Monster.Number, isBoss ? Math.Max(rules.MinimumKills, total / 4) : total, step.Map.Name));
                break;
            }

            case "hunting":
                kills.Add(new KillSpec(entry.Monster.Number, total, step.Map.Name));
                break;

            case "collection":
            {
                var next = step.Map.Monsters[Math.Min(step.MonsterIndex + 1, step.Map.Monsters.Count - 1)];
                kills.Add(new KillSpec(entry.Monster.Number, Math.Max(rules.MinimumKills, total / 2), step.Map.Name));
                if (next.Monster.Number != entry.Monster.Number)
                {
                    kills.Add(new KillSpec(next.Monster.Number, Math.Max(rules.MinimumKills, total - (total / 2)), step.Map.Name));
                }

                break;
            }

            case "challenge":
                kills.Add(new KillSpec(entry.Monster.Number, KillModel.Kills(minutes * 1.5, rules.KillsPerMinute, server, rules), step.Map.Name));
                break;

            default:
                // The prototype's gold quest: a party of five different classes kills the strongest monsters.
                kills.Add(new KillSpec(entry.Monster.Number, Math.Max(rules.MinimumKills, total / 6), step.Map.Name));
                partySize = 5;
                distinct = 5;
                break;
        }

        // The level of a quest is only used to scale the rewards, it doesn't limit who can take it.
        var scaleLevel = Math.Max(1.0, (index + 0.5) * 400.0 / (Pattern.Length + 1));
        var rewards = new List<RewardSpec>
        {
            new("Money", RoundTo((int)(40 * Math.Pow(scaleLevel, 1.5)), 100), null, false),
            new("Experience", RoundTo((int)(scaleLevel * scaleLevel * 8), 100), null, false),
        };
        if (StatPoints.TryGetValue((kind, ordinal), out var points))
        {
            rewards.Add(new RewardSpec("LevelUpPoints", points, null, false));
        }

        if (Valuables.TryGetValue((kind, ordinal), out var valuable))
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
            1,
            0,
            index > 0,
            partySize,
            distinct,
            kills,
            Array.Empty<EventSpec>(),
            rewards);
    }

    private static int RoundTo(int value, int unit) => Math.Max(unit, (value + (unit / 2)) / unit * unit);

    /// <summary>
    /// Groups the monsters by the map where they are found most. The maps are ordered by their weakest monster,
    /// the monsters of a map from the weakest to the strongest.
    /// </summary>
    private static List<MapLadder> BuildMaps(GameCatalog catalog)
    {
        var monsters = catalog.Monsters.ToDictionary(m => m.Number);
        return catalog.Spawns
            .Where(s => !ExcludedMapWords.Any(w => s.MapName.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .Where(s => monsters.TryGetValue(s.Monster, out var m) && m.Level > 0 && m.Health > 0)
            .GroupBy(s => s.Monster)
            .Select(g => g.OrderByDescending(s => s.Quantity).ThenBy(s => s.Map).First())
            .GroupBy(s => s.MapName)
            .Select(g => new MapLadder(
                g.Key,
                g.Select(s => new LadderEntry(monsters[s.Monster]))
                    .OrderBy(e => e.Monster.Level)
                    .ThenBy(e => e.Monster.Number)
                    .ToList()))
            .OrderBy(m => m.Monsters[0].Monster.Level)
            .ThenBy(m => m.Name, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>
    /// Spreads the quests over the maps, at least two for every map, more for the maps with more monsters,
    /// and picks the monsters of a map evenly from the weakest to the strongest.
    /// </summary>
    private static List<MapStep> PickSteps(IReadOnlyList<MapLadder> maps, int questCount)
    {
        var allocation = maps.Select(m => Math.Min(2, m.Monsters.Count)).ToArray();
        var missing = questCount - allocation.Sum();
        while (missing > 0)
        {
            var best = -1;
            for (var i = 0; i < maps.Count; i++)
            {
                if (allocation[i] < maps[i].Monsters.Count
                    && (best < 0 || maps[i].Monsters.Count - allocation[i] > maps[best].Monsters.Count - allocation[best]))
                {
                    best = i;
                }
            }

            if (best < 0)
            {
                break;
            }

            allocation[best]++;
            missing--;
        }

        var steps = new List<MapStep>();
        for (var i = 0; i < maps.Count; i++)
        {
            var count = allocation[i];
            for (var j = 0; j < count; j++)
            {
                var index = count == 1 ? 0 : (int)Math.Round(j * (maps[i].Monsters.Count - 1.0) / (count - 1));
                steps.Add(new MapStep(maps[i], index));
            }
        }

        return steps.Take(questCount).ToList();
    }

    private sealed record LadderEntry(MonsterInfo Monster);

    private sealed record MapLadder(string Name, IReadOnlyList<LadderEntry> Monsters);

    private sealed record MapStep(MapLadder Map, int MonsterIndex);
}
