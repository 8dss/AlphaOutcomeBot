using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaOutcomeBot.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketHidden : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsHidden",
                table: "Markets",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsHidden",
                table: "Markets");
        }
    }
}
