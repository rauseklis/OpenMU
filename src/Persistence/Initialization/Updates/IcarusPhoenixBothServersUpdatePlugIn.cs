// <copyright file="IcarusPhoenixBothServersUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lets the Icarus Phoenix invasion run on both game servers (empty server ids = all) instead of only game
/// server 0. The other settings are kept. Updates the stored configuration if it exists already.
/// </summary>
[PlugIn]
[Guid("71B4AAE8-358E-4E06-BA3C-7E18CE76935B")]
public sealed class IcarusPhoenixBothServersUpdatePlugIn : UpdatePlugInBase
{
    /// <inheritdoc />
    public override string Name => "Icarus Phoenix invasion on both servers";

    /// <inheritdoc />
    public override string Description => "The Icarus Phoenix invasion runs on both game servers (was game server 0 only).";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.IcarusPhoenixBothServers;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 24, 14, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var typeId = typeof(IcarusPhoenixInvasionPlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (plugInConfiguration?.GetConfiguration<IcarusPhoenixInvasionConfiguration>(DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance) is not { } configuration)
        {
            // Not stored: the default configuration already runs on both servers.
            return ValueTask.CompletedTask;
        }

        configuration.GameServerIds.Clear();
        plugInConfiguration.SetConfiguration(configuration, DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance);
        return ValueTask.CompletedTask;
    }
}
