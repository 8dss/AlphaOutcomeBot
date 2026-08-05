using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaOutcomeBot.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddResolutionFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastResolutionAttemptAt",
                table: "Markets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RawEvidence",
                table: "Markets",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResolutionAttempts",
                table: "Markets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolvedAt",
                table: "Markets",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastResolutionAttemptAt",
                table: "Markets");

            migrationBuilder.DropColumn(
                name: "RawEvidence",
                table: "Markets");

            migrationBuilder.DropColumn(
                name: "ResolutionAttempts",
                table: "Markets");

            migrationBuilder.DropColumn(
                name: "ResolvedAt",
                table: "Markets");
        }
    }
}
