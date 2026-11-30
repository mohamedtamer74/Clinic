using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ImproveClinicWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_DoctorId",
                table: "Appointments");

            migrationBuilder.AddColumn<decimal>(
                name: "PaidAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RefundedAmount",
                table: "Invoices",
                type: "decimal(18,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<Guid>(
                name: "Version",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "Version",
                table: "Appointments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "InvoiceTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    IsOpeningBalance = table.Column<bool>(type: "bit", nullable: false),
                    LastAction = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    CreatedById = table.Column<int>(type: "int", nullable: true),
                    CreateDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ModifiedUserId = table.Column<int>(type: "int", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvoiceTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InvoiceTransactions_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InvoiceTransactions_Users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InvoiceTransactions_Users_ModifiedUserId",
                        column: x => x.ModifiedUserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorId_AppointmentDate",
                table: "Appointments",
                columns: new[] { "DoctorId", "AppointmentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceTransactions_CreatedById",
                table: "InvoiceTransactions",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceTransactions_InvoiceId",
                table: "InvoiceTransactions",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceTransactions_LastAction",
                table: "InvoiceTransactions",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_InvoiceTransactions_ModifiedUserId",
                table: "InvoiceTransactions",
                column: "ModifiedUserId");
            // Existing settled invoices are explicitly tagged opening balances, not new cash movements.
            // The old checkup stored TotalAmount after discount; restore its gross value once.
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM Invoices WHERE TotalAmount < 0 OR Discount < 0)
                    THROW 50001, 'Review invalid legacy invoice amounts before migrating.', 1;
                UPDATE i SET i.TotalAmount = i.TotalAmount + COALESCE(i.Discount, 0)
                FROM Invoices i INNER JOIN Appointments a ON a.Id = i.AppointmentId
                WHERE a.Status = 3 AND i.Discount > 0;

                IF EXISTS (SELECT 1 FROM Invoices WHERE Discount > TotalAmount)
                    THROW 50002, 'Review legacy invoice discounts before migrating.', 1;

                UPDATE Invoices SET
                    PaidAmount = CASE WHEN Status IN (2, 3) THEN TotalAmount - COALESCE(Discount, 0) ELSE 0 END,
                    RefundedAmount = CASE WHEN Status = 3 THEN TotalAmount - COALESCE(Discount, 0) ELSE 0 END,
                    Version = NEWID();
                UPDATE Appointments SET Version = NEWID();
                UPDATE Appointments SET Status = 8 WHERE Status = 4 AND CheckInTime IS NOT NULL;
                UPDATE a SET VisitId = v.Id FROM Appointments a INNER JOIN Visits v ON v.AppointmentId = a.Id;
                UPDATE v SET PrescriptionId = p.Id FROM Visits v INNER JOIN Prescriptions p ON p.VisitId = v.Id;

                INSERT INTO InvoiceTransactions (InvoiceId, Type, Amount, IsOpeningBalance, LastAction, CreateDate)
                SELECT Id, 1, PaidAmount, 1, 'I', CreateDate FROM Invoices WHERE Status IN (2, 3);
                INSERT INTO InvoiceTransactions (InvoiceId, Type, Amount, IsOpeningBalance, LastAction, CreateDate)
                SELECT Id, 2, RefundedAmount, 1, 'I', CreateDate FROM Invoices WHERE Status = 3;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM InvoiceTransactions WHERE IsOpeningBalance = 0)
                    THROW 50003, 'Cannot remove the cash ledger after recording transactions. Restore a verified backup instead.', 1;
                UPDATE i SET i.TotalAmount = i.TotalAmount - COALESCE(i.Discount, 0)
                FROM Invoices i INNER JOIN Appointments a ON a.Id = i.AppointmentId
                WHERE a.Status = 3 AND i.Discount > 0;
                UPDATE Appointments SET Status = 5 WHERE Status = 8;
                """);

            migrationBuilder.DropTable(
                name: "InvoiceTransactions");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_DoctorId_AppointmentDate",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "PaidAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "RefundedAmount",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorId",
                table: "Appointments",
                column: "DoctorId");
        }
    }
}
