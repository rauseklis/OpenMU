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
    /// <summary>
    /// The chains in the order of their index, with the number of quests of each.
    /// </summary>
    public static readonly IReadOnlyList<(string Chain, int Quests)> Chains = new[]
    {
        ("story", 20),
        ("hunting", 14),
        ("collection", 8),
        ("challenge", 7),
        ("gold", 1),
    };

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
    /// Generates the quests of a chapter.
    /// </summary>
    /// <param name="chapter">The chapter, 1 to 50.</param>
    /// <param name="server">The server the kill counts are made for.</param>
    /// <param name="catalog">The monsters and maps.</param>
    /// <param name="rules">The rules.</param>
    /// <returns>The quests, ordered by chain and number.</returns>
    public static IReadOnlyList<QuestSpec> Generate(int chapter, ServerProfile server, GameCatalog catalog, ChapterRules rules)
    {
        var ladder = BuildLadder(catalog);
        var quests = new List<QuestSpec>();
        for (var chainIndex = 0; chainIndex < Chains.Count; chainIndex++)
        {
            var (chain, count) = Chains[chainIndex];
            for (var step = 0; step < count; step++)
            {
                quests.Add(CreateQuest(chapter, chainIndex, chain, step, count, server, ladder, rules));
            }
        }

        return quests;
    }

    private static QuestSpec CreateQuest(int chapter, int chainIndex, string chain, int step, int count, ServerProfile server, IReadOnlyList<LadderEntry> ladder, ChapterRules rules)
    {
        var isGold = chain == "gold";
        var minLevel = isGold ? 350 : 1 + (step * 400 / count);
        var maxLevel = isGold ? 400 : (step + 1) * 400 / count;
        var minutes = KillModel.TargetMinutes(chapter, step, count);
        var progress = isGold ? 1.0 : (step + 0.5) / count;
        var kills = new List<KillSpec>();
        var partySize = 0;
        var distinct = 0;

        switch (chain)
        {
            case "story":
            case "hunting":
            {
                var isBoss = chain == "story" && (step + 1) % 5 == 0;
                var entry = isBoss ? PickBoss(ladder, progress) : PickFromMapStart(ladder, progress, step == 0 ? null : (step - 0.5) / count);
                var total = KillModel.Kills(minutes, rules.KillsPerMinute, server, rules);
                kills.Add(new KillSpec(entry.Monster.Number, isBoss ? Math.Max(rules.MinimumKills, total / 4) : total, entry.MapName));
                break;
            }

            case "collection":
            {
                var total = KillModel.Kills(minutes, rules.KillsPerMinute, server, rules);
                var first = PickFromMapStart(ladder, progress, step == 0 ? null : (step - 0.5) / count);
                var second = PickFromMapStart(ladder, Math.Min(1.0, progress + (0.5 / count)), progress);
                kills.Add(new KillSpec(first.Monster.Number, Math.Max(rules.MinimumKills, total / 2), first.MapName));
                if (second.Monster.Number != first.Monster.Number)
                {
                    kills.Add(new KillSpec(second.Monster.Number, Math.Max(rules.MinimumKills, total - (total / 2)), second.MapName));
                }

                break;
            }

            case "challenge":
            {
                var entry = PickTough(ladder, progress);
                kills.Add(new KillSpec(entry.Monster.Number, KillModel.Kills(minutes * 1.5, rules.KillsPerMinute, server, rules), entry.MapName));
                break;
            }

            default:
            {
                // The prototype's gold quest: a party of five different classes kills the toughest monsters.
                var entry = PickBoss(ladder, 1.0);
                kills.Add(new KillSpec(entry.Monster.Number, Math.Max(rules.MinimumKills, KillModel.Kills(minutes, rules.KillsPerMinute, server, rules) / 6), entry.MapName));
                partySize = 5;
                distinct = 5;
                break;
            }
        }

        var midLevel = (minLevel + maxLevel) / 2.0;
        var rewards = new List<RewardSpec>
        {
            new("Money", RoundTo((int)(40 * Math.Pow(midLevel, 1.5)), 100), null, false),
            new("Experience", RoundTo((int)(midLevel * midLevel * 8), 100), null, false),
        };
        if (StatPoints.TryGetValue((chain, step), out var points))
        {
            rewards.Add(new RewardSpec("LevelUpPoints", points, null, false));
        }

        if (Valuables.TryGetValue((chain, step), out var valuable))
        {
            rewards.Add(new RewardSpec("Item", valuable.Amount, valuable.Key, true));
        }

        return new QuestSpec(
            $"c{chapter:000}-{chain}-{step + 1:00}",
            chapter,
            chain,
            100 + ((chapter - 1) * Chains.Count) + chainIndex,
            (3 * step) + 1,
            $"{char.ToUpperInvariant(chain[0])}{chain[1..]} {step + 1}",
            minLevel,
            maxLevel,
            step > 0,
            partySize,
            distinct,
            kills,
            Array.Empty<EventSpec>(),
            rewards);
    }

    private static int RoundTo(int value, int unit) => Math.Max(unit, (value + (unit / 2)) / unit * unit);

    private static List<LadderEntry> BuildLadder(GameCatalog catalog)
    {
        var monsters = catalog.Monsters.ToDictionary(m => m.Number);
        return catalog.Spawns
            .Where(s => !ExcludedMapWords.Any(w => s.MapName.Contains(w, StringComparison.OrdinalIgnoreCase)))
            .Where(s => monsters.TryGetValue(s.Monster, out var m) && m.Level > 0 && m.Health > 0)
            .GroupBy(s => s.Monster)
            .Select(g => g.OrderByDescending(s => s.Quantity).ThenBy(s => s.Map).First())
            .Select(s => new LadderEntry(monsters[s.Monster], s.MapName))
            .GroupBy(e => e.MapName)
            .OrderBy(g => g.Min(e => e.Monster.Level))
            .ThenBy(g => g.Key, StringComparer.Ordinal)
            .SelectMany(g => g.OrderBy(e => e.Monster.Level).ThenBy(e => e.Monster.Number))
            .ToList();
    }

    private static LadderEntry PickAt(IReadOnlyList<LadderEntry> ladder, double progress) => ladder[(int)Math.Round(progress * (ladder.Count - 1))];

    /// <summary>
    /// Picks the monster at the progress, but the first quest on a map always uses the weakest monster of that map.
    /// </summary>
    private static LadderEntry PickFromMapStart(IReadOnlyList<LadderEntry> ladder, double progress, double? previousProgress)
    {
        var entry = PickAt(ladder, progress);
        if (previousProgress is double previous && PickAt(ladder, previous).MapName == entry.MapName)
        {
            return entry;
        }

        return ladder.First(e => e.MapName == entry.MapName);
    }

    private static LadderEntry PickTough(IReadOnlyList<LadderEntry> ladder, double progress)
    {
        var index = (int)Math.Round(progress * (ladder.Count - 1));
        return ladder.Skip(Math.Max(0, index - 4)).Take(9).OrderByDescending(e => e.Monster.Health).ThenBy(e => e.Monster.Number).First();
    }

    private static LadderEntry PickBoss(IReadOnlyList<LadderEntry> ladder, double progress)
    {
        var index = (int)Math.Round(progress * (ladder.Count - 1));
        return ladder.Skip(Math.Max(0, index - 9)).Take(14).OrderByDescending(e => e.Monster.Health).ThenBy(e => e.Monster.Number).First();
    }

    private sealed record LadderEntry(MonsterInfo Monster, string MapName);
}
