// <copyright file="WhiteRabbitBothServersUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.GameLogic.PlugIns.InvasionEvents;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Lets the White Rabbit invasion run on both game servers (empty server ids = all) with 10 rabbits each
/// (instead of only game server 0 with 15), and adds Elbeland as a fourth spawn map. The other settings
/// (times, duration, drops) are kept. Updates the stored configuration if it exists already.
/// </summary>
[PlugIn]
[Guid("A1E7C3F9-2B48-4D16-9C5A-7E0B2D6F84A3")]
public sealed class WhiteRabbitBothServersUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>The number of rabbits per map on both servers.</summary>
    internal const ushort RabbitsPerMap = 10;

    /// <summary>The White Rabbit monster number.</summary>
    private const ushort WhiteRabbitNumber = 413;

    // The spawn maps: Lorencia (0), Noria (3), Devias (2) and Elbeland (51).
    private static readonly ushort[] SpawnMapIds = [0, 3, 2, 51];

    /// <inheritdoc />
    public override string Name => "White Rabbit invasion on both servers";

    /// <inheritdoc />
    public override string Description => "The White Rabbit invasion runs on both game servers with 10 rabbits each (was 15 on game server 0 only), and also spawns in Elbeland.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.WhiteRabbitBothServers;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 23, 23, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        var typeId = typeof(WhiteRabbitInvasionPlugIn).GUID;
        var plugInConfiguration = gameConfiguration.PlugInConfigurations.FirstOrDefault(c => c.TypeId == typeId);
        if (plugInConfiguration is null)
        {
            // Not created yet: the server creates it at start with the default configuration, which already has these values.
            return ValueTask.CompletedTask;
        }

        // The server writes plug-in configurations with empty reference metadata ("$id": "", "$values").
        var configuration = plugInConfiguration.GetConfiguration<WhiteRabbitInvasionConfiguration>(DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance)
            ?? WhiteRabbitInvasionConfiguration.Default;

        // Run on every game server.
        configuration.GameServerIds.Clear();

        var maps = new List<ushort>(SpawnMapIds);
        var rabbit = configuration.Mobs.FirstOrDefault(m => m.MonsterId == WhiteRabbitNumber);
        if (rabbit is null)
        {
            configuration.Mobs.Clear();
            configuration.Mobs.Add(new InvasionSpawnConfiguration(WhiteRabbitNumber, RabbitsPerMap, maps, SpawnMapStrategy.AllMaps));
        }
        else
        {
            rabbit.Count = RabbitsPerMap;
            rabbit.MapIds = maps;
            rabbit.MapStrategy = SpawnMapStrategy.AllMaps;
        }

        plugInConfiguration.SetConfiguration(configuration, DarkInvasionBothServersUpdatePlugIn.ServerLikeReferenceHandler.Instance);
        return ValueTask.CompletedTask;
    }
}
