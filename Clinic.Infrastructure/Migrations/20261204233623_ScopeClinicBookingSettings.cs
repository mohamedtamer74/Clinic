using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ScopeClinicBookingSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicBookingSettings_SingleClinic",
                table: "ClinicBookingSettings");

            migrationBuilder.DropIndex(
                name: "IX_ClinicBookingForceOperations_Status",
                table: "ClinicBookingForceOperations");

            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "ClinicBookingForceOperations",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AlterColumn<int>(
                name: "ClinicId",
                table: "ClinicBookingForceOperations",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicBookingSettings_ClinicId",
                table: "ClinicBookingSettings",
                sql: "[Id] > 0");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicBookingForceOperations_ClinicId",
                table: "ClinicBookingForceOperations",
                column: "ClinicId",
                unique: true,
                filter: "[Status] = 0");

            migrationBuilder.AddForeignKey(
                name: "FK_ClinicBookingForceOperations_ClinicBookingSettings_ClinicId",
                table: "ClinicBookingForceOperations",
                column: "ClinicId",
                principalTable: "ClinicBookingSettings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClinicBookingForceOperations_ClinicBookingSettings_ClinicId",
                table: "ClinicBookingForceOperations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicBookingSettings_ClinicId",
                table: "ClinicBookingSettings");

            migrationBuilder.DropIndex(
                name: "IX_ClinicBookingForceOperations_ClinicId",
                table: "ClinicBookingForceOperations");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "ClinicBookingForceOperations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicBookingSettings_SingleClinic",
                table: "ClinicBookingSettings",
                sql: "[Id] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicBookingForceOperations_Status",
                table: "ClinicBookingForceOperations",
                column: "Status",
                unique: true,
                filter: "[Status] = 0");
        }
    }
}
