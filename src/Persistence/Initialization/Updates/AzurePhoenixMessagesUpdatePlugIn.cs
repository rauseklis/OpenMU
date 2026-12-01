// <copyright file="AzurePhoenixMessagesUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Names the boss of the Icarus Phoenix invasion in its messages: "the Phoenix" becomes "the Azure Phoenix".
/// Only a message which still has its old default text is changed; a message somebody wrote in the admin panel
/// stays, and so do all other settings. Safe to run twice.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("3D7B9E15-6A2C-4B80-9F41-E5C2A8D07B63")]
public class AzurePhoenixMessagesUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The plug-in name.
    /// </summary>
    internal const string PlugInName = "Azure Phoenix in the Icarus invasion messages";

    /// <summary>
    /// The plug-in description.
    /// </summary>
    internal const string PlugInDescription = "The Icarus Phoenix invasion messages name the Azure Phoenix instead of 'the Phoenix'; changed messages stay.";

    /// <summary>
    /// The old default texts of the messages.
    /// </summary>
    public const string OldStartMessage = "[{mapName}] The fallen angels gather around the Phoenix! The battle for Loch's Feather begins in 10 minutes.";

    /// <summary>
    /// The old default end message.
    /// </summary>
    public const string OldEndMessage = "[{mapName}] The Phoenix was not defeated. The fallen angels withdraw.";

    /// <summary>
    /// The old default battle message.
    /// </summary>
    public const string OldBattleMessage = "[{mapName}] The battle has begun! Defeat every fallen angel to make the Phoenix appear.";

    /// <summary>
    /// The old default message when the Phoenix appears.
    /// </summary>
    public const string OldAppearedMessage = "[{mapName}] The army has fallen! The Phoenix appears!";

    /// <summary>
    /// The old default message when the Phoenix was killed.
    /// </summary>
    public const string OldKilledMessage = "[{mapName}] The Phoenix has been defeated! Loch's Feather goes to: {winners}";

    /// <summary>
    /// The old default message when the Phoenix was killed without a winner.
    /// </summary>
    public const string OldKilledNoWinnerMessage = "[{mapName}] The Phoenix has been defeated, but nobody dealt enough damage to earn Loch's Feather.";

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.AzurePhoenixMessages;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var typeId = typeof(IcarusPhoenixInvasionPlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);

        // Not created yet: the server creates it at start with the new default messages.
        if (plugInConfiguration?.GetConfiguration<IcarusPhoenixInvasionConfiguration>(DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance) is not { } configuration)
        {
            return ValueTask.CompletedTask;
        }

        var defaults = IcarusPhoenixInvasionConfiguration.Default;
        var changed = false;
        configuration.StartMessage = Replace(configuration.StartMessage, OldStartMessage, defaults.StartMessage, ref changed);
        configuration.EndMessage = Replace(configuration.EndMessage, OldEndMessage, defaults.EndMessage, ref changed);
        configuration.BattleMessage = Replace(configuration.BattleMessage, OldBattleMessage, defaults.BattleMessage, ref changed);
        configuration.PhoenixAppearedMessage = Replace(configuration.PhoenixAppearedMessage, OldAppearedMessage, defaults.PhoenixAppearedMessage, ref changed);
        configuration.PhoenixKilledMessage = Replace(configuration.PhoenixKilledMessage, OldKilledMessage, defaults.PhoenixKilledMessage, ref changed);
        configuration.PhoenixKilledNoWinnerMessage = Replace(configuration.PhoenixKilledNoWinnerMessage, OldKilledNoWinnerMessage, defaults.PhoenixKilledNoWinnerMessage, ref changed);

        if (changed)
        {
            plugInConfiguration.SetConfiguration(configuration, DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance);
        }

        return ValueTask.CompletedTask;
    }

    private static LocalizedString Replace(LocalizedString current, string oldDefault, LocalizedString newDefault, ref bool changed)
    {
        if (current.Value != oldDefault)
        {
            return current;
        }

        changed = true;
        return newDefault;
    }
}
