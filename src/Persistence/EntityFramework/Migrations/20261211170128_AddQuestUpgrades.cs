// <copyright file="20261211170128_AddQuestUpgrades.cs" company="MUnique">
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
    [Migration("20261211170128_AddQuestUpgrades")]
    public partial class AddQuestUpgrades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BuffRewardId",
                schema: "config",
                table: "QuestReward",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MaximumResets",
                schema: "config",
                table: "QuestDefinition",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "MinimumResets",
                schema: "config",
                table: "QuestDefinition",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "RequiredPartySize",
                schema: "config",
                table: "QuestDefinition",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresPreviousQuest",
                schema: "config",
                table: "QuestDefinition",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "QuestStatPoints",
                schema: "data",
                table: "Character",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "QuestEventRequirement",
                schema: "config",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    QuestDefinitionId = table.Column<Guid>(type: "uuid", nullable: true),
                    EventType = table.Column<int>(type: "integer", nullable: false),
                    EventLevel = table.Column<byte>(type: "smallint", nullable: false),
                    MinimumNumber = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestEventRequirement", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestEventRequirement_QuestDefinition_QuestDefinitionId",
                        column: x => x.QuestDefinitionId,
                        principalSchema: "config",
                        principalTable: "QuestDefinition",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QuestEventRequirementState",
                schema: "data",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequirementId = table.Column<Guid>(type: "uuid", nullable: true),
                    CharacterQuestStateId = table.Column<Guid>(type: "uuid", nullable: true),
                    Count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QuestEventRequirementState", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QuestEventRequirementState_CharacterQuestState_CharacterQue~",
                        column: x => x.CharacterQuestStateId,
                        principalSchema: "data",
                        principalTable: "CharacterQuestState",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_QuestEventRequirementState_QuestEventRequirement_Requiremen~",
                        column: x => x.RequirementId,
                        principalSchema: "config",
                        principalTable: "QuestEventRequirement",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_QuestReward_BuffRewardId",
                schema: "config",
                table: "QuestReward",
                column: "BuffRewardId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestEventRequirement_QuestDefinitionId",
                schema: "config",
                table: "QuestEventRequirement",
                column: "QuestDefinitionId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestEventRequirementState_CharacterQuestStateId",
                schema: "data",
                table: "QuestEventRequirementState",
                column: "CharacterQuestStateId");

            migrationBuilder.CreateIndex(
                name: "IX_QuestEventRequirementState_RequirementId",
                schema: "data",
                table: "QuestEventRequirementState",
                column: "RequirementId");

            migrationBuilder.AddForeignKey(
                name: "FK_QuestReward_MagicEffectDefinition_BuffRewardId",
                schema: "config",
                table: "QuestReward",
                column: "BuffRewardId",
                principalSchema: "config",
                principalTable: "MagicEffectDefinition",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_QuestReward_MagicEffectDefinition_BuffRewardId",
                schema: "config",
                table: "QuestReward");

            migrationBuilder.DropTable(
                name: "QuestEventRequirementState",
                schema: "data");

            migrationBuilder.DropTable(
                name: "QuestEventRequirement",
                schema: "config");

            migrationBuilder.DropIndex(
                name: "IX_QuestReward_BuffRewardId",
                schema: "config",
                table: "QuestReward");

            migrationBuilder.DropColumn(
                name: "BuffRewardId",
                schema: "config",
                table: "QuestReward");

            migrationBuilder.DropColumn(
                name: "MaximumResets",
                schema: "config",
                table: "QuestDefinition");

            migrationBuilder.DropColumn(
                name: "MinimumResets",
                schema: "config",
                table: "QuestDefinition");

            migrationBuilder.DropColumn(
                name: "RequiredPartySize",
                schema: "config",
                table: "QuestDefinition");

            migrationBuilder.DropColumn(
                name: "RequiresPreviousQuest",
                schema: "config",
                table: "QuestDefinition");

            migrationBuilder.DropColumn(
                name: "QuestStatPoints",
                schema: "data",
                table: "Character");
        }
    }
}
