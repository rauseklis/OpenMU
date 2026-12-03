// <copyright file="CastleSiegePerServerDatabaseTests.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Tests;

using System.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using MUnique.OpenMU.DataModel.Configuration;
using MUnique.OpenMU.DataModel.Entities;
using MUnique.OpenMU.Interfaces;
using MUnique.OpenMU.Persistence;
using MUnique.OpenMU.Persistence.EntityFramework;
using MUnique.OpenMU.Persistence.EntityFramework.Json;
using MUnique.OpenMU.Persistence.Initialization.Updates;
using MUnique.OpenMU.PlugIns;
using Npgsql;

/// <summary>
/// Checks the per-server Castle Siege migration and installer on a disposable PostgreSQL database, like on the live server:
/// an existing castle gets the first game server, a second castle can have the same gates and statues,
/// and the installer sets Saturday for server 1 and Sunday for server 0.
/// </summary>
[TestFixture]
public class CastleSiegePerServerDatabaseTests
{
    private const string DatabaseName = "mu_castle_siege_per_server_20261203";
    private const string Connection = "Host=127.0.0.1;Port=55520;Database=" + DatabaseName + ";User Id=castlesiegevalidation;Command Timeout=300;";
    private const string PreviousMigration = "20261126120000_AddServerRequestFilterDisabled";

    /// <summary>
    /// Creates a fresh database, moves it back before the migration, fills an old castle, upgrades it and runs the installer.
    /// </summary>
    [Test]
    [Explicit("Requires CASTLE_SIEGE_DATABASE_FIXTURE=disposable and the task-owned loopback 55520 cluster.")]
    public async Task UpgradeSeparatesCastlesPerServerAsync()
    {
        Assert.That(Environment.GetEnvironmentVariable("CASTLE_SIEGE_DATABASE_FIXTURE"), Is.EqualTo("disposable"));
        ConnectionConfigurator.Initialize(new FixtureConnections());
        JsonConverterRegistry.RegisterConverter(new LocalizedStringJsonConverter());
        JsonConverterRegistry.RegisterConverter(new BinaryAsHexJsonConverter());

        var provider = new PersistenceContextProvider(NullLoggerFactory.Instance, null);
        using (await provider.ReCreateDatabaseAsync().ConfigureAwait(false))
        {
            await new MUnique.OpenMU.Persistence.Initialization.VersionSeasonSix.DataInitialization(provider, NullLoggerFactory.Instance)
                .CreateInitialDataAsync(2, false)
                .ConfigureAwait(false);
        }

        // Back to the schema which the live server has now.
        await using (var database = new EntityDataContext())
        {
            await database.GetService<IMigrator>().MigrateAsync(PreviousMigration).ConfigureAwait(false);
        }

        Assert.That(await CountAsync("SELECT count(*) FROM information_schema.columns WHERE table_name='CastleSiegeData' AND column_name='GameServerId'").ConfigureAwait(false), Is.Zero);
        var castles = await CountAsync("SELECT count(*) FROM data.\"CastleSiegeData\"").ConfigureAwait(false);
        var gatesAndStatues = await CountAsync("SELECT count(*) FROM data.\"CastleSiegeNpcState\"").ConfigureAwait(false);
        Assert.That(castles, Is.EqualTo(1), "The initialization creates the one old castle.");
        Assert.That(gatesAndStatues, Is.GreaterThan(0));
        await ExecuteAsync("UPDATE data.\"CastleSiegeData\" SET \"TributeMoney\" = 4242").ConfigureAwait(false);

        // The upgrade, like on the live server.
        await provider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
        Assert.That(await CountAsync("SELECT count(*) FROM data.\"CastleSiegeData\" WHERE \"GameServerId\" = 0 AND \"TributeMoney\" = 4242").ConfigureAwait(false), Is.EqualTo(1), "The old castle belongs to server 0.");
        Assert.That(await CountAsync("SELECT count(*) FROM data.\"CastleSiegeNpcState\"").ConfigureAwait(false), Is.EqualTo(gatesAndStatues), "The old gates and statues are kept.");

        // A second castle with the same gates and statues for server 1.
        using (var context = provider.CreateNewContext())
        {
            var oldCastle = (await context.GetAsync<CastleSiegeData>().ConfigureAwait(false)).Single();
            var newCastle = context.CreateNew<CastleSiegeData>();
            newCastle.GameServerId = 1;
            foreach (var state in oldCastle.NpcStates)
            {
                var copy = context.CreateNew<CastleSiegeNpcState>();
                copy.MonsterNumber = state.MonsterNumber;
                copy.InstanceId = state.InstanceId;
                copy.CurrentHp = state.CurrentHp;
                newCastle.NpcStates.Add(copy);
            }

            Assert.That(await context.SaveChangesAsync().ConfigureAwait(false), Is.True);
        }

        Assert.That(await CountAsync("SELECT count(*) FROM data.\"CastleSiegeNpcState\"").ConfigureAwait(false), Is.EqualTo(gatesAndStatues * 2));

        // The installer runs once, as on the next start of the live server.
        await ExecuteAsync($"DELETE FROM config.\"ConfigurationUpdate\" WHERE \"Version\" = {(int)UpdateVersion.CastleSiegePerServer}").ConfigureAwait(false);
        Assert.That(await CastleSiegePerServerInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.True);
        await ExecuteAsync($"INSERT INTO config.\"ConfigurationUpdate\" (\"Id\", \"Version\", \"Name\", \"Description\", \"InstalledAt\") VALUES (gen_random_uuid(), {(int)UpdateVersion.CastleSiegePerServer}, 'test', 'test', now())").ConfigureAwait(false);
        Assert.That(await CastleSiegePerServerInstaller.ApplyIfNeededAsync(provider).ConfigureAwait(false), Is.False);

        using (var reload = provider.CreateNewContext())
        {
            var servers = (await reload.GetAsync<GameServerDefinition>().ConfigureAwait(false)).ToList();
            TestContext.WriteLine($"Game servers: {string.Join(", ", servers.Select(server => $"{server.ServerID}: shift {server.CastleSiegeDayShift}, min {server.CastleSiegeRegisterMinMembers}, test {server.CastleSiegeCrownWithoutSwitches}"))}");
            Assert.That(servers.Single(server => server.ServerID == 0).CastleSiegeDayShift, Is.EqualTo(1), "Inferno 500x: Sunday.");
            Assert.That(servers.Where(server => server.ServerID != 0).All(server => server.CastleSiegeDayShift == 0), Is.True, "Other servers: Saturday.");
            Assert.That(servers.All(server => server.CastleSiegeRegisterMinMembers == 1 && server.CastleSiegeCrownWithoutSwitches), Is.True);
        }

        await using (var database = new EntityDataContext())
        {
            Assert.That(database.Database.HasPendingModelChanges(), Is.False, "The model snapshot matches the model.");
        }

        // The migration can be undone and applied again.
        await ExecuteAsync("DELETE FROM data.\"CastleSiegeNpcState\" WHERE \"CastleSiegeDataId\" IN (SELECT \"Id\" FROM data.\"CastleSiegeData\" WHERE \"GameServerId\" = 1)").ConfigureAwait(false);
        await ExecuteAsync("DELETE FROM data.\"CastleSiegeData\" WHERE \"GameServerId\" = 1").ConfigureAwait(false);
        await using (var database = new EntityDataContext())
        {
            await database.GetService<IMigrator>().MigrateAsync(PreviousMigration).ConfigureAwait(false);
        }

        await provider.ApplyAllPendingUpdatesAsync().ConfigureAwait(false);
        Assert.That(await provider.IsDatabaseUpToDateAsync().ConfigureAwait(false), Is.True);
    }

    private static async Task<long> CountAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Connection);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = new NpgsqlCommand(sql, connection);
        return Convert.ToInt64(await command.ExecuteScalarAsync().ConfigureAwait(false));
    }

    private static async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Connection);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private sealed class FixtureConnections : IDatabaseConnectionSettingProvider
    {
        public Task? Initialization => null;

        public Task InitializeAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public ConnectionSetting GetConnectionSetting<TContextType>()
            where TContextType : DbContext => this.GetConnectionSetting(typeof(TContextType));

        public ConnectionSetting GetConnectionSetting(Type contextType) => new() { ContextTypeName = contextType.FullName, ConnectionString = Connection, DatabaseEngine = DatabaseEngine.Npgsql };
    }
}
