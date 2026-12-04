using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceSessionServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_DeviceBookings_Time",
                table: "DeviceBookings");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ClinicDevices_HoursAndFee",
                table: "ClinicDevices");

            migrationBuilder.DropColumn(
                name: "IsPriority",
                table: "DeviceBookings");

            migrationBuilder.DropColumn(
                name: "ClosesAt",
                table: "ClinicDevices");

            migrationBuilder.DropColumn(
                name: "OpensAt",
                table: "ClinicDevices");

            migrationBuilder.DropColumn(
                name: "SessionFee",
                table: "ClinicDevices");

            migrationBuilder.DropColumn(
                name: "SessionMinutes",
                table: "ClinicDevices");

            migrationBuilder.DropColumn(
                name: "WorkingDays",
                table: "ClinicDevices");

            migrationBuilder.AddColumn<int>(
                name: "ActualMinutes",
                table: "DeviceBookings",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BillableServices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BillableServices", x => x.Id);
                    table.CheckConstraint("CK_BillableServices_UnitPrice", "[UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_BillableServices_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BillableServices_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DeviceSessionLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeviceBookingId = table.Column<int>(type: "int", nullable: false),
                    BillableServiceId = table.Column<int>(type: "int", nullable: false),
                    ServiceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceSessionLines", x => x.Id);
                    table.CheckConstraint("CK_DeviceSessionLines_QuantityAndPrice", "[Quantity] BETWEEN 1 AND 10000 AND [UnitPrice] >= 0");
                    table.ForeignKey(
                        name: "FK_DeviceSessionLines_BillableServices_BillableServiceId",
                        column: x => x.BillableServiceId,
                        principalTable: "BillableServices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DeviceSessionLines_DeviceBookings_DeviceBookingId",
                        column: x => x.DeviceBookingId,
                        principalTable: "DeviceBookings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_DeviceBookings_Time",
                table: "DeviceBookings",
                sql: "[EndsAt] > [StartsAt] AND [EndsAt] <= DATEADD(day, 1, CONVERT(datetime2, CONVERT(date, [StartsAt]))) AND [Status] BETWEEN 1 AND 4 AND ([ActualMinutes] IS NULL OR [ActualMinutes] BETWEEN 1 AND 1440)");

            migrationBuilder.CreateIndex(
                name: "IX_BillableServices_CreatedById",
                table: "BillableServices",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_BillableServices_LastAction",
                table: "BillableServices",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_BillableServices_ModifiedUserId",
                table: "BillableServices",
                column: "ModifiedUserId");

            migrationBuilder.CreateIndex(
                name: "IX_BillableServices_Name",
                table: "BillableServices",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DeviceSessionLines_BillableServiceId",
                table: "DeviceSessionLines",
                column: "BillableServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceSessionLines_DeviceBookingId_BillableServiceId",
                table: "DeviceSessionLines",
                columns: new[] { "DeviceBookingId", "BillableServiceId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM BillableServices)
                    OR EXISTS (SELECT 1 FROM DeviceBookings b WHERE b.ActualMinutes IS NOT NULL
                        OR CONVERT(date, b.StartsAt) <> CONVERT(date, b.EndsAt)
                        OR NOT EXISTS (SELECT 1 FROM Invoices i WHERE i.DeviceBookingId = b.Id))
                    THROW 50001, 'Preserve service and session records before reverting this migration.', 1;
                """);

            migrationBuilder.DropTable(
                name: "DeviceSessionLines");

            migrationBuilder.DropTable(
                name: "BillableServices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_DeviceBookings_Time",
                table: "DeviceBookings");

            migrationBuilder.DropColumn(
                name: "ActualMinutes",
                table: "DeviceBookings");

            migrationBuilder.AddColumn<bool>(
                name: "IsPriority",
                table: "DeviceBookings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ClosesAt",
                table: "ClinicDevices",
                type: "time(0)",
                nullable: false,
                defaultValue: new TimeOnly(17, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "OpensAt",
                table: "ClinicDevices",
                type: "time(0)",
                nullable: false,
                defaultValue: new TimeOnly(9, 0, 0));

            migrationBuilder.AddColumn<decimal>(
                name: "SessionFee",
                table: "ClinicDevices",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SessionMinutes",
                table: "ClinicDevices",
                type: "int",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "WorkingDays",
                table: "ClinicDevices",
                type: "int",
                nullable: false,
                defaultValue: 127);

            migrationBuilder.AddCheckConstraint(
                name: "CK_DeviceBookings_Time",
                table: "DeviceBookings",
                sql: "[EndsAt] > [StartsAt] AND CONVERT(date, [StartsAt]) = CONVERT(date, [EndsAt]) AND [Status] BETWEEN 1 AND 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClinicDevices_HoursAndFee",
                table: "ClinicDevices",
                sql: "[WorkingDays] BETWEEN 1 AND 127 AND [OpensAt] < [ClosesAt] AND [SessionMinutes] BETWEEN 1 AND DATEDIFF(minute, [OpensAt], [ClosesAt]) AND [SessionFee] >= 0");
        }
    }
}
