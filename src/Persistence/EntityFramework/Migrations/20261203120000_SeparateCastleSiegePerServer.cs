// <copyright file="20261203120000_SeparateCastleSiegePerServer.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.Persistence.EntityFramework.Migrations;

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

/// <summary>
/// Every game server gets its own castle: the castle state and the guild registrations get the id of their game server
/// (existing rows belong to game server 0), the gates and statues are unique per castle, and every game server gets
/// its own Castle Siege day shift, minimum guild members and crown test mode.
/// </summary>
[DbContext(typeof(EntityDataContext))]
[Migration("20261203120000_SeparateCastleSiegePerServer")]
public sealed class SeparateCastleSiegePerServer : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte>(name: "GameServerId", schema: "data", table: "CastleSiegeData", type: "smallint", nullable: false, defaultValue: (byte)0);
        migrationBuilder.AddColumn<byte>(name: "GameServerId", schema: "data", table: "CastleSiegeGuildRegistration", type: "smallint", nullable: false, defaultValue: (byte)0);

        // The new unique index starts with the foreign key column, so it replaces the plain foreign key index, too.
        migrationBuilder.DropIndex(name: "IX_CastleSiegeNpcState_MonsterNumber_InstanceId", schema: "data", table: "CastleSiegeNpcState");
        migrationBuilder.DropIndex(name: "IX_CastleSiegeNpcState_CastleSiegeDataId", schema: "data", table: "CastleSiegeNpcState");
        migrationBuilder.CreateIndex(
            name: "IX_CastleSiegeNpcState_CastleSiegeDataId_MonsterNumber_InstanceId",
            schema: "data",
            table: "CastleSiegeNpcState",
            columns: new[] { "CastleSiegeDataId", "MonsterNumber", "InstanceId" },
            unique: true);

        migrationBuilder.AddColumn<byte>(name: "CastleSiegeDayShift", schema: "config", table: "GameServerDefinition", type: "smallint", nullable: false, defaultValue: (byte)0);
        migrationBuilder.AddColumn<int>(name: "CastleSiegeRegisterMinMembers", schema: "config", table: "GameServerDefinition", type: "integer", nullable: true);
        migrationBuilder.AddColumn<bool>(name: "CastleSiegeCrownWithoutSwitches", schema: "config", table: "GameServerDefinition", type: "boolean", nullable: false, defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "CastleSiegeCrownWithoutSwitches", schema: "config", table: "GameServerDefinition");
        migrationBuilder.DropColumn(name: "CastleSiegeRegisterMinMembers", schema: "config", table: "GameServerDefinition");
        migrationBuilder.DropColumn(name: "CastleSiegeDayShift", schema: "config", table: "GameServerDefinition");

        migrationBuilder.DropIndex(name: "IX_CastleSiegeNpcState_CastleSiegeDataId_MonsterNumber_InstanceId", schema: "data", table: "CastleSiegeNpcState");
        migrationBuilder.CreateIndex(name: "IX_CastleSiegeNpcState_CastleSiegeDataId", schema: "data", table: "CastleSiegeNpcState", column: "CastleSiegeDataId");
        // Not unique on rollback: once each game server has its own castle, two castles legitimately hold NPC
        // states with the same MonsterNumber/InstanceId, so a unique index here would fail to rebuild.
        migrationBuilder.CreateIndex(
            name: "IX_CastleSiegeNpcState_MonsterNumber_InstanceId",
            schema: "data",
            table: "CastleSiegeNpcState",
            columns: new[] { "MonsterNumber", "InstanceId" });

        migrationBuilder.DropColumn(name: "GameServerId", schema: "data", table: "CastleSiegeGuildRegistration");
        migrationBuilder.DropColumn(name: "GameServerId", schema: "data", table: "CastleSiegeData");
    }
}
