using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Smoothy.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAppointmentLocationAndOverlapConstraint : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationType",
                table: "Appointments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

                migrationBuilder.Sql("""CREATE EXTENSION IF NOT EXISTS btree_gist;""");
                migrationBuilder.Sql("""
                    ALTER TABLE "Appointments"
                    ADD CONSTRAINT "ex_appointments_no_overlap"
                    EXCLUDE USING gist (
                        "BusinessId" WITH =,
                        tstzrange("StartTime", "EndTime") WITH &&
                    ) WHERE ("Status" <> 4);
                    """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Appointments" DROP CONSTRAINT "ex_appointments_no_overlap";""");
            
            migrationBuilder.DropColumn(
                name: "LocationType",
                table: "Appointments");
        }
    }
}
