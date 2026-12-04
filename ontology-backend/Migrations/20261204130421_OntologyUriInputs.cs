using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace ontology_backend.Migrations
{
    /// <inheritdoc />
    public partial class OntologyUriInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "DomainArea",
                table: "AiSystems",
                newName: "RoleUri");

            migrationBuilder.RenameColumn(
                name: "DataType",
                table: "AiSystems",
                newName: "DomainUri");

            migrationBuilder.AddColumn<string>(
                name: "ExplanationJson",
                table: "AnalysisHistories",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "InputSnapshotJson",
                table: "AnalysisHistories",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RiskCategoryLabel",
                table: "AnalysisHistories",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<List<string>>(
                name: "DataTypeUris",
                table: "AiSystems",
                type: "text[]",
                nullable: false);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "AiSystems",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "AiSystems",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Organizations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiSystems_OrganizationId",
                table: "AiSystems",
                column: "OrganizationId");

            migrationBuilder.AddForeignKey(
                name: "FK_AiSystems_Organizations_OrganizationId",
                table: "AiSystems",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AiSystems_Organizations_OrganizationId",
                table: "AiSystems");

            migrationBuilder.DropTable(
                name: "Organizations");

            migrationBuilder.DropIndex(
                name: "IX_AiSystems_OrganizationId",
                table: "AiSystems");

            migrationBuilder.DropColumn(
                name: "ExplanationJson",
                table: "AnalysisHistories");

            migrationBuilder.DropColumn(
                name: "InputSnapshotJson",
                table: "AnalysisHistories");

            migrationBuilder.DropColumn(
                name: "RiskCategoryLabel",
                table: "AnalysisHistories");

            migrationBuilder.DropColumn(
                name: "DataTypeUris",
                table: "AiSystems");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "AiSystems");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "AiSystems");

            migrationBuilder.RenameColumn(
                name: "RoleUri",
                table: "AiSystems",
                newName: "DomainArea");

            migrationBuilder.RenameColumn(
                name: "DomainUri",
                table: "AiSystems",
                newName: "DataType");
        }
    }
}
