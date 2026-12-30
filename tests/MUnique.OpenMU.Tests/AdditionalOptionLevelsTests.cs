// <copyright file="AdditionalOptionLevelsTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.PlayerActions.ItemConsumeActions;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix;

/// <summary>
/// Tests the additional item option up to level seven: +28, shields +35.
/// </summary>
[TestFixture]
public class AdditionalOptionLevelsTests
{
    /// <summary>
    /// A new database has seven levels for the options of weapons, armor, shields and wings, but not of jewelry.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseHasSevenLevelsAsync()
    {
        var (_, configuration) = await CreateAsync().ConfigureAwait(false);

        AssertLevels(configuration);
    }

    /// <summary>
    /// The update changes an existing database once, including the stored Jewel of Soul rate.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task InstallerAppliesOnceAsync()
    {
        var (provider, _) = await CreateAsync().ConfigureAwait(false);

        // Puts the database back into the state before the update.
        using (var context = provider.CreateNewContext())
        {
            var old = (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
            foreach (var option in NormalOptions(old))
            {
                foreach (var level in option.LevelDependentOptions.Where(l => l.Level > 4).ToList())
                {
                    option.LevelDependentOptions.Remove(level);
                }
            }

            SetSoulRate(old, 50);
            foreach (var update in (await context.GetAsync<ConfigurationUpdate>().ConfigureAwait(false)).Where(u => u.Version == (int)UpdateVersion.LifeOptionAndSoulRate).ToList())
            {
                await context.DeleteAsync(update).ConfigureAwait(false);
            }

            await context.SaveChangesAsync().ConfigureAwait(false);
        }

        Assert.That(await LifeOptionAndSoulRateInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True, "first start");
        Assert.That(await LifeOptionAndSoulRateInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False, "second start");

        using var reloaded = provider.CreateNewContext();
        var result = (await reloaded.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single();
        AssertLevels(result);
        Assert.That(SoulValue(result, "SuccessRatePercentage"), Is.EqualTo(65));
        Assert.That(SoulValue(result, "SuccessRateBonusWithLuckPercentage"), Is.EqualTo(25));
    }

    private static void AssertLevels(GameConfiguration configuration)
    {
        var sevenLevels = NormalOptions(configuration).Where(o => o.LevelDependentOptions.Max(l => l.Level) == 7).ToList();
        Assert.That(NormalOptions(configuration).Any(o => o.LevelDependentOptions.Max(l => l.Level) == 4), Is.False);
        Assert.That(sevenLevels, Is.Not.Empty);

        float Top(string definitionName) => configuration.ItemOptions.Single(d => d.Name == definitionName)
            .PossibleOptions.Single().LevelDependentOptions.Single(l => l.Level == 7).PowerUpDefinition!.Boost!.ConstantValue!.Value;
        Assert.That(Top("Base Defense Option"), Is.EqualTo(28));
        Assert.That(Top("Defense Rate (PvM) Option"), Is.EqualTo(35));
        Assert.That(Top("Wings of Heaven Options"), Is.EqualTo(28));
        Assert.That(Top("Wings of Elf Options"), Is.EqualTo(0.07f).Within(0.0001f));

        var jewelry = configuration.ItemOptions.Single(d => d.Name == "Health recover for jewelery");
        Assert.That(jewelry.PossibleOptions.Single().LevelDependentOptions.Max(l => l.Level), Is.EqualTo(3));
    }

    private static IEnumerable<IncreasableItemOption> NormalOptions(GameConfiguration configuration)
        => configuration.ItemOptions.SelectMany(d => d.PossibleOptions)
            .Where(o => o.OptionType == ItemOptionTypes.Option && o.LevelDependentOptions.Any());

    private static PlugInConfiguration SoulPlugIn(GameConfiguration configuration)
        => configuration.PlugInConfigurations.Single(p => p.TypeId == typeof(SoulJewelConsumeHandlerPlugIn).GUID);

    private static int SoulValue(GameConfiguration configuration, string name)
        => JsonNode.Parse(SoulPlugIn(configuration).CustomConfiguration!)!.AsObject()
            .Single(p => string.Equals(p.Key, name, StringComparison.OrdinalIgnoreCase)).Value!.GetValue<int>();

    private static void SetSoulRate(GameConfiguration configuration, int rate)
    {
        var plugIn = SoulPlugIn(configuration);
        var json = JsonNode.Parse(plugIn.CustomConfiguration!)!.AsObject();
        var key = json.Single(p => string.Equals(p.Key, "SuccessRatePercentage", StringComparison.OrdinalIgnoreCase)).Key;
        json[key] = rate;
        plugIn.CustomConfiguration = json.ToJsonString();
    }

    private static async Task<(InMemoryPersistenceContextProvider Provider, GameConfiguration Configuration)> CreateAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        await new DataInitialization(provider, NullLoggerFactory.Instance).CreateInitialDataAsync(1, false).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (provider, (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).Single());
    }
}
