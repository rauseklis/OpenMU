// <copyright file="Program.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.QuestContent;

using System.IO;
using System.Text.Json;
using MUnique.OpenMU.QuestContent.Catalog;
using MUnique.OpenMU.QuestContent.Checking;
using MUnique.OpenMU.QuestContent.Generation;
using MUnique.OpenMU.QuestContent.Rules;
using MUnique.OpenMU.QuestContent.Texts;

/// <summary>
/// Entry point of the quest content tool.
/// </summary>
public static class Program
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    /// <summary>
    /// Runs the tool: <c>catalog --out dir</c> or <c>generate --chapter n --out dir</c>.
    /// </summary>
    /// <param name="args">The command line arguments.</param>
    /// <returns>The exit code; 1 when the checker found problems.</returns>
    public static async Task<int> Main(string[] args)
    {
        var outDir = GetOption(args, "--out") ?? "out";
        Directory.CreateDirectory(outDir);
        var catalog = await CatalogBuilder.BuildAsync().ConfigureAwait(false);
        if (args.Length > 0 && args[0] == "catalog")
        {
            await File.WriteAllTextAsync(Path.Combine(outDir, "catalog.json"), JsonSerializer.Serialize(catalog, Options)).ConfigureAwait(false);
            return 0;
        }

        if (args.Length > 0 && args[0] == "generate" && int.TryParse(GetOption(args, "--chapter"), out var chapter))
        {
            var rules = ChapterRules.Load(Path.Combine(AppContext.BaseDirectory, "content", "rules.json"));
            var storyPath = Path.Combine(AppContext.BaseDirectory, "content", "story", $"chapter-{chapter:000}.json");
            var story = File.Exists(storyPath) ? StoryFile.Load(storyPath) : null;
            var names = catalog.Monsters.ToDictionary(m => m.Number, m => m.Name);
            foreach (var server in Enum.GetValues<ServerProfile>())
            {
                var quests = ChapterGenerator.Generate(chapter, server, catalog, rules);
                var problems = ChapterChecker.Check(quests, catalog, rules);
                foreach (var problem in problems)
                {
                    Console.Error.WriteLine($"{problem.QuestId}: {problem.Message}");
                }

                if (problems.Count > 0)
                {
                    return 1;
                }

                if (story is not null)
                {
                    quests = TextExport.WithTitles(quests, story, names);
                }

                var path = Path.Combine(outDir, $"chapter-{chapter:000}.{server.ToString().ToLowerInvariant()}.json");
                await File.WriteAllTextAsync(path, JsonSerializer.Serialize(quests, Options)).ConfigureAwait(false);
                Console.WriteLine($"{path}: {quests.Count} quests");
            }

            if (story is not null)
            {
                var entries = TextExport.Build(ChapterGenerator.Generate(chapter, ServerProfile.X5, catalog, rules), story, names);
                await File.WriteAllTextAsync(Path.Combine(outDir, $"chapter-{chapter:000}.texts.json"), JsonSerializer.Serialize(entries, Options)).ConfigureAwait(false);
            }

            return 0;
        }

        Console.WriteLine("Usage: catalog --out <dir> | generate --chapter <n> --out <dir>");
        return 2;
    }

    private static string? GetOption(string[] args, string name)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
