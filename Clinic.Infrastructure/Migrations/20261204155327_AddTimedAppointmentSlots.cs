using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTimedAppointmentSlots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BookingMode",
                table: "Appointments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "SlotDurationMinutes",
                table: "Appointments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ActiveTimedSlot",
                table: "Appointments",
                columns: new[] { "DoctorId", "AppointmentDate" },
                unique: true,
                filter: "[BookingMode] = 2 AND [Status] <> 2 AND [LastAction] <> N'D'");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Appointments_BookingSlot",
                table: "Appointments",
                sql: "([BookingMode] = 1 AND [SlotDurationMinutes] IS NULL) OR ([BookingMode] = 2 AND [SlotDurationMinutes] IS NOT NULL AND [SlotDurationMinutes] > 0 AND [SlotDurationMinutes] <= 1440)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_ActiveTimedSlot",
                table: "Appointments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Appointments_BookingSlot",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "BookingMode",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "SlotDurationMinutes",
                table: "Appointments");
        }
    }
}
