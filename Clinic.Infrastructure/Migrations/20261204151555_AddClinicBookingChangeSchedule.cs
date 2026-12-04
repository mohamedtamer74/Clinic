using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicBookingChangeSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "ScheduledEffectiveDate",
                table: "ClinicBookingSettings",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ScheduledMode",
                table: "ClinicBookingSettings",
                type: "int",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicBookingSettings_ScheduledChange",
                table: "ClinicBookingSettings",
                sql: "([ScheduledMode] IS NULL AND [ScheduledEffectiveDate] IS NULL) OR ([ScheduledMode] IS NOT NULL AND [ScheduledEffectiveDate] IS NOT NULL AND [ScheduledMode] IN (1, 2) AND [ScheduledMode] <> [Mode])");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicBookingSettings_ScheduledChange",
                table: "ClinicBookingSettings");

            migrationBuilder.DropColumn(
                name: "ScheduledEffectiveDate",
                table: "ClinicBookingSettings");

            migrationBuilder.DropColumn(
                name: "ScheduledMode",
                table: "ClinicBookingSettings");
        }
    }
}
