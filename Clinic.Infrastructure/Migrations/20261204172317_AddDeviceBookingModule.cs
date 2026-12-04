using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceBookingModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Invoices_AppointmentId",
                table: "Invoices");

            migrationBuilder.AlterColumn<int>(
                name: "AppointmentId",
                table: "Invoices",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "DeviceBookingId",
                table: "Invoices",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicDevices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    WorkingDays = table.Column<int>(type: "int", nullable: false),
                    OpensAt = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    ClosesAt = table.Column<TimeOnly>(type: "time(0)", nullable: false),
                    SessionMinutes = table.Column<int>(type: "int", nullable: false),
                    SessionFee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicDevices", x => x.Id);
                    table.CheckConstraint("CK_ClinicDevices_HoursAndFee", "[WorkingDays] BETWEEN 1 AND 127 AND [OpensAt] < [ClosesAt] AND [SessionMinutes] BETWEEN 1 AND DATEDIFF(minute, [OpensAt], [ClosesAt]) AND [SessionFee] >= 0");
                    table.ForeignKey(
                        name: "FK_ClinicDevices_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClinicDevices_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DeviceBookings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeviceId = table.Column<int>(type: "int", nullable: false),
                    PatientId = table.Column<int>(type: "int", nullable: false),
                    VisitId = table.Column<int>(type: "int", nullable: true),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsPriority = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceBookings", x => x.Id);
                    table.CheckConstraint("CK_DeviceBookings_Time", "[EndsAt] > [StartsAt] AND CONVERT(date, [StartsAt]) = CONVERT(date, [EndsAt]) AND [Status] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_DeviceBookings_ClinicDevices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "ClinicDevices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeviceBookings_Patients_PatientId",
                        column: x => x.PatientId,
                        principalTable: "Patients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeviceBookings_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DeviceBookings_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DeviceBookings_Visits_VisitId",
                        column: x => x.VisitId,
                        principalTable: "Visits",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_AppointmentId",
                table: "Invoices",
                column: "AppointmentId",
                unique: true,
                filter: "[AppointmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_DeviceBookingId",
                table: "Invoices",
                column: "DeviceBookingId",
                unique: true,
                filter: "[DeviceBookingId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Invoices_SingleSource",
                table: "Invoices",
                sql: "([AppointmentId] IS NOT NULL AND [DeviceBookingId] IS NULL) OR ([AppointmentId] IS NULL AND [DeviceBookingId] IS NOT NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDevices_CreatedById",
                table: "ClinicDevices",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDevices_LastAction",
                table: "ClinicDevices",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDevices_ModifiedUserId",
                table: "ClinicDevices",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicDevices_Name",
                table: "ClinicDevices",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_CreatedById",
                table: "DeviceBookings",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_DeviceId_StartsAt",
                table: "DeviceBookings",
                columns: new[] { "DeviceId", "StartsAt" });

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_LastAction",
                table: "DeviceBookings",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_ModifiedUserId",
                table: "DeviceBookings",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_PatientId",
                table: "DeviceBookings",
                column: "PatientId");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_ReservedStart",
                table: "DeviceBookings",
                columns: new[] { "DeviceId", "StartsAt" },
                unique: true,
                filter: "[Status] <> 3 AND [LastAction] <> N'D'");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceBookings_VisitId",
                table: "DeviceBookings",
                column: "VisitId");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_DeviceBookings_DeviceBookingId",
                table: "Invoices",
                column: "DeviceBookingId",
                principalTable: "DeviceBookings",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM Invoices WHERE DeviceBookingId IS NOT NULL)
                    THROW 50001, 'Device session invoices must be preserved before reverting this migration.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_DeviceBookings_DeviceBookingId",
                table: "Invoices");

            migrationBuilder.DropTable(
                name: "DeviceBookings");

            migrationBuilder.DropTable(
                name: "ClinicDevices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_AppointmentId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_DeviceBookingId",
                table: "Invoices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Invoices_SingleSource",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "DeviceBookingId",
                table: "Invoices");

            migrationBuilder.AlterColumn<int>(
                name: "AppointmentId",
                table: "Invoices",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_AppointmentId",
                table: "Invoices",
                column: "AppointmentId",
                unique: true);
        }
    }
}
