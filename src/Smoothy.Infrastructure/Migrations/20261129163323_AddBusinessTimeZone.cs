using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Smoothy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBusinessTimeZone : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TimeZone",
                table: "Businesses",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "Asia/Jerusalem");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TimeZone",
                table: "Businesses");
        }
    }
}
