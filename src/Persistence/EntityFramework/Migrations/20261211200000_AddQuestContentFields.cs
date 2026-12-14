// <copyright file="20261211200000_AddQuestContentFields.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

#nullable disable

using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MUnique.OpenMU.Persistence.EntityFramework.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(EntityDataContext))]
    [Migration("20261211200000_AddQuestContentFields")]
    public partial class AddQuestContentFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "LimitedToResets",
                schema: "config",
                table: "QuestDefinition",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "RequiredDistinctClasses",
                schema: "config",
                table: "QuestDefinition",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "OncePerAccount",
                schema: "config",
                table: "QuestReward",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "AccountQuestClaim",
                schema: "data",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Group = table.Column<short>(type: "smallint", nullable: false),
                    Number = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccountQuestClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AccountQuestClaim_Account_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "data",
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccountQuestClaim_AccountId",
                schema: "data",
                table: "AccountQuestClaim",
                column: "AccountId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AccountQuestClaim",
                schema: "data");

            migrationBuilder.DropColumn(
                name: "OncePerAccount",
                schema: "config",
                table: "QuestReward");

            migrationBuilder.DropColumn(
                name: "RequiredDistinctClasses",
                schema: "config",
                table: "QuestDefinition");

            migrationBuilder.DropColumn(
                name: "LimitedToResets",
                schema: "config",
                table: "QuestDefinition");
        }
    }
}
