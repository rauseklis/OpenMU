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

    // Stat points per quest: chain, step (0-based), points. Ordinary quests give 25 to 100, milestones more.
    private static readonly Dictionary<(string, int), int> StatPoints = new()
    {
        [("story", 3)] = 25,
        [("story", 8)] = 100,
        [("story", 13)] = 50,
        [("story", 19)] = 200,
        [("hunting", 10)] = 25,
        [("hunting", 31)] = 25,
        [("hunting", 52)] = 25,
        [("collection", 8)] = 25,
        [("collection", 18)] = 50,
        [("challenge", 6)] = 25,
        [("challenge", 19)] = 50,
        [("gold", 0)] = 200,
    };

    // Valuables per quest, always once per account.
    private static readonly Dictionary<(string, int), (string Key, int Amount)> Valuables = new()
    {
        [("story", 3)] = ("JewelOfBless", 1),
        [("story", 8)] = ("JewelOfSoul", 1),
        [("story", 13)] = ("JewelOfBless", 2),
        [("story", 19)] = ("JewelOfChaos", 1),
        [("hunting", 52)] = ("JewelOfBless", 1),
        [("collection", 18)] = ("JewelOfSoul", 1),
        [("challenge", 19)] = ("JewelOfChaos", 1),
        [("gold", 0)] = ("JewelOfCreation", 1),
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
        var kinds = BuildKinds(maps.Count);
        var quests = new List<QuestSpec>();
        var perKind = new Dictionary<string, int>();
        for (var index = 0; index < steps.Count; index++)
        {
            var kind = kinds[index];
            var ordinal = perKind.GetValueOrDefault(kind);
            perKind[kind] = ordinal + 1;
            quests.Add(CreateQuest(chapter, index, steps.Count, kind, ordinal, steps[index], server, rules));
        }

        return quests;
    }

    // Every map opens with a story quest; the last maps also close with one, until the story is told.
    // The very last quest of the chapter is the gold quest.
    private static string[] BuildKinds(int mapCount)
    {
        var kinds = new List<string>();
        for (var map = 0; map < mapCount; map++)
        {
            var closesWithStory = map >= mapCount - (StoryQuests - mapCount);
            kinds.AddRange(new[] { "story", "hunting", "collection", "hunting", "challenge", "hunting", "collection", "hunting", "challenge", closesWithStory ? "story" : "hunting" });
        }

        kinds[^2] = "story";
        kinds[^1] = "gold";
        return kinds.ToArray();
    }

    private static QuestSpec CreateQuest(int chapter, int index, int questCount, string kind, int ordinal, MapStep step, ServerProfile server, ChapterRules rules)
    {
        var minutes = KillModel.TargetMinutes(chapter, index, questCount);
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
        var scaleLevel = Math.Max(1.0, (index + 0.5) * 400.0 / questCount);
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
            FirstQuestLevel,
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
    /// Picks the monsters of the ten quests of a map: from the weakest to the strongest, repeating them when there are fewer than ten.
    /// </summary>
    private static IEnumerable<MapStep> PickSteps(MapLadder map)
    {
        var count = map.Monsters.Count;
        return Enumerable.Range(0, QuestsPerMap).Select(j => new MapStep(
            map,
            count < QuestsPerMap ? j * count / QuestsPerMap : (int)Math.Round(j * (count - 1.0) / (QuestsPerMap - 1))));
    }

    private sealed record LadderEntry(MonsterInfo Monster);

    private sealed record MapLadder(string Name, IReadOnlyList<LadderEntry> Monsters);

    private sealed record MapStep(MapLadder Map, int MonsterIndex);
}
