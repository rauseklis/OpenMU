// <copyright file="GoldenDragonMessagesUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Announces the Golden Invasion as "Golden Dragon invasion in ...". Only a message which still has its old default
/// text is changed; a message somebody wrote in the admin panel stays. Safe to run twice.
/// </summary>
[PlugIn]
[Guid("1E6C8A40-93D2-4F7B-B5A9-7D02E4C61F83")]
public sealed class GoldenDragonMessagesUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The old default start message.
    /// </summary>
    public const string OldStartMessage = "[{mapName}] Golden invasion!";

    /// <summary>
    /// The old default end message.
    /// </summary>
    public const string OldEndMessage = "[{mapName}] Golden invasion has ended.";

    /// <summary>
    /// The new start message.
    /// </summary>
    public const string NewStartMessage = "Golden Dragon invasion in {mapName}!";

    /// <summary>
    /// The new end message.
    /// </summary>
    public const string NewEndMessage = "Golden Dragon invasion in {mapName} has ended.";

    /// <inheritdoc />
    public override string Name => "Golden Dragon invasion messages";

    /// <inheritdoc />
    public override string Description => "The Golden Invasion is announced as 'Golden Dragon invasion in ...'; changed messages stay.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.GoldenDragonMessages;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var handler = DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance;
        var typeId = typeof(GoldenInvasionPlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);

        // Not created yet: the server creates it at start with the new default messages.
        if (plugInConfiguration?.GetConfiguration<PeriodicInvasionConfiguration>(handler) is not { } configuration)
        {
            return ValueTask.CompletedTask;
        }

        var changed = false;
        if (configuration.StartMessage.Value == OldStartMessage)
        {
            configuration.StartMessage = NewStartMessage;
            changed = true;
        }

        if (configuration.EndMessage.Value == OldEndMessage)
        {
            configuration.EndMessage = NewEndMessage;
            changed = true;
        }

        if (changed)
        {
            plugInConfiguration.SetConfiguration(configuration, handler);
        }

        return ValueTask.CompletedTask;
    }
}
