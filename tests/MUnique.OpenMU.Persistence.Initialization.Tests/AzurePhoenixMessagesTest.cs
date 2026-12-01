// <copyright file="AzurePhoenixMessagesTest.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Tests;

using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.Persistence.InMemory;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Tests that the Icarus Phoenix invasion messages name the Azure Phoenix.
/// </summary>
[TestFixture]
internal class AzurePhoenixMessagesTest
{
    private static readonly DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler Handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;

    /// <summary>
    /// Registers the string converter which the server registers at its start (see Startup/Program.cs), so that the
    /// messages are written and read as on the live server.
    /// </summary>
    [SetUp]
    public void RegisterServerConverters()
    {
        JsonConverterRegistry.ClearConverters();
        JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
    }

    /// <summary>
    /// Removes the converter again.
    /// </summary>
    [TearDown]
    public void ClearServerConverters() => JsonConverterRegistry.ClearConverters();

    /// <summary>
    /// A new database gets the messages with the Azure Phoenix.
    /// </summary>
    /// <returns>The task.</returns>
    [Test]
    public async Task NewDatabaseNamesTheAzurePhoenixAsync()
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);

        var invasion = GetPlugInConfiguration(configuration).GetConfiguration<IcarusPhoenixInvasionConfiguration>(Handler)!;
        AssertAzureMessages(invasion);
    }

    /// <summary>
    /// The update changes the old default messages (like the live server has), keeps a message somebody changed and
    /// the other settings, also when applied twice.
    /// </summary>
    /// <param name="withReferenceMetadata">Whether the stored configuration has reference metadata, as written by the server.</param>
    /// <returns>The task.</returns>
    [TestCase(true)]
    [TestCase(false)]
    public async Task UpdateChangesOldDefaultsAndKeepsOwnTextsAsync(bool withReferenceMetadata)
    {
        var provider = new InMemoryPersistenceContextProvider();
        var configuration = await CreateConfigurationAsync(provider).ConfigureAwait(false);
        var plugInConfiguration = GetPlugInConfiguration(configuration);

        var live = IcarusPhoenixInvasionConfiguration.Default;
        live.StartMessage = AzurePhoenixMessagesUpdatePlugIn.OldStartMessage;
        live.EndMessage = AzurePhoenixMessagesUpdatePlugIn.OldEndMessage;
        live.BattleMessage = AzurePhoenixMessagesUpdatePlugIn.OldBattleMessage;
        live.PhoenixAppearedMessage = AzurePhoenixMessagesUpdatePlugIn.OldAppearedMessage;
        live.PhoenixKilledMessage = AzurePhoenixMessagesUpdatePlugIn.OldKilledMessage;
        live.PhoenixKilledNoWinnerMessage = "Own text";
        live.Timetable = [new TimeOnly(21, 30)];
        plugInConfiguration.SetConfiguration(live, withReferenceMetadata ? Handler : null);

        var update = new AzurePhoenixMessagesUpdatePlugIn();
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);
        await update.ApplyUpdateAsync(provider.CreateNewContext(), configuration).ConfigureAwait(false);

        var invasion = plugInConfiguration.GetConfiguration<IcarusPhoenixInvasionConfiguration>(Handler)!;
        var defaults = IcarusPhoenixInvasionConfiguration.Default;
        Assert.That(invasion.StartMessage.Value, Is.EqualTo(defaults.StartMessage.Value));
        Assert.That(invasion.EndMessage.Value, Is.EqualTo(defaults.EndMessage.Value));
        Assert.That(invasion.BattleMessage.Value, Is.EqualTo(defaults.BattleMessage.Value));
        Assert.That(invasion.PhoenixAppearedMessage.Value, Is.EqualTo(defaults.PhoenixAppearedMessage.Value));
        Assert.That(invasion.PhoenixKilledMessage.Value, Is.EqualTo(defaults.PhoenixKilledMessage.Value));
        Assert.That(invasion.PhoenixKilledNoWinnerMessage.Value, Is.EqualTo("Own text"), "A changed message stays.");
        Assert.That(invasion.Timetable, Is.EqualTo(new[] { new TimeOnly(21, 30) }), "Other settings are kept.");
        Assert.That(invasion.StartMessage.Value, Does.Contain("Azure Phoenix"));
    }

    private static void AssertAzureMessages(IcarusPhoenixInvasionConfiguration invasion)
    {
        var messages = new[]
        {
            invasion.StartMessage, invasion.EndMessage, invasion.BattleMessage, invasion.PhoenixAppearedMessage,
            invasion.PhoenixKilledMessage, invasion.PhoenixKilledNoWinnerMessage,
        };
        Assert.That(messages.Select(m => m.Value), Has.All.Contains("Azure Phoenix"));
    }

    private static PlugInConfiguration GetPlugInConfiguration(GameConfiguration configuration)
        => configuration.PlugInConfigurations.Single(c => c.TypeId == typeof(IcarusPhoenixInvasionPlugIn).GUID);

    private static async Task<GameConfiguration> CreateConfigurationAsync(InMemoryPersistenceContextProvider provider)
    {
        await new VersionSeasonSix.DataInitialization(provider, new NullLoggerFactory()).CreateInitialDataAsync(1, true).ConfigureAwait(false);
        using var context = provider.CreateNewContext();
        return (await context.GetAsync<GameConfiguration>().ConfigureAwait(false)).First();
    }
}
