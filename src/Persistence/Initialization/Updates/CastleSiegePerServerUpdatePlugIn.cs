// <copyright file="CastleSiegePerServerUpdatePlugIn.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.Initialization.Updates;

using System.Runtime.InteropServices;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.PlugIns;

/// <summary>
/// Sets the Castle Siege settings of the two game servers, which now have their own castle each:
/// Ember 5x (server 1) keeps the battle on Saturday, Inferno 500x (server 0) moves it one day later to Sunday.
/// Both servers allow guilds with one member to register and use the crown test mode (no switches needed),
/// so that two players can test the siege. Running it again gives the same result.
/// </summary>
[PlugIn]
[Display(Name = PlugInName, Description = PlugInDescription)]
[Guid("C5B4E790-3C7D-41AF-80F2-83B470B9A80E")]
public class CastleSiegePerServerUpdatePlugIn : UpdatePlugInBase
{
    /// <summary>
    /// The game server id of Inferno 500x, whose siege moves to Sunday.
    /// </summary>
    internal const byte SundayServerId = 0;

    /// <summary>
    /// The minimum number of guild members to register for the siege, on both servers.
    /// </summary>
    internal const int RegisterMinMembers = 1;

    /// <summary>
    /// Gets the plugin name.
    /// </summary>
    internal const string PlugInName = "Castle Siege per game server";

    /// <summary>
    /// Gets the plugin description.
    /// </summary>
    internal const string PlugInDescription = "Own castle per server: 5x siege on Saturday, 500x on Sunday; 1 guild member to register and crown test mode (no switches) on both.";

    /// <inheritdoc />
    public override UpdateVersion Version => UpdateVersion.CastleSiegePerServer;

    /// <inheritdoc />
    public override string DataInitializationKey => VersionSeasonSix.DataInitialization.Id;

    /// <inheritdoc />
    public override string Name => PlugInName;

    /// <inheritdoc />
    public override string Description => PlugInDescription;

    /// <inheritdoc />
    public override bool IsMandatory => true;

    /// <inheritdoc />
    public override DateTime CreatedAt => new(2026, 12, 3, 12, 0, 0, DateTimeKind.Utc);

    /// <inheritdoc />
    protected override async ValueTask ApplyAsync(IContext context, GameConfiguration gameConfiguration)
    {
        foreach (var server in (await context.GetAsync<GameServerDefinition>().ConfigureAwait(false))
                     .Where(server => server.GameConfiguration is { } configuration && configuration.GetId() == gameConfiguration.GetId()))
        {
            server.CastleSiegeDayShift = server.ServerID == SundayServerId ? (byte)1 : (byte)0;
            server.CastleSiegeRegisterMinMembers = RegisterMinMembers;
            server.CastleSiegeCrownWithoutSwitches = true;
        }
    }
}
