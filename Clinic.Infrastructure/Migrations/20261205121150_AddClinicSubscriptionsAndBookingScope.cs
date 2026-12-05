using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicSubscriptionsAndBookingScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Contacts_ContactId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Doctors_DoctorId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Patients_PatientId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Specialties_SpecialtyId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_SpecialtyId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_ContactId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_PatientId",
                table: "Appointments");

            // Existing booking records belong to the original clinic.
            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "Specialties",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "Doctors",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "Appointments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            foreach (var table in new[] { "Specialties", "Doctors", "Appointments" })
            {
                migrationBuilder.AlterColumn<int>(
                    name: "ClinicId",
                    table: table,
                    type: "int",
                    nullable: false,
                    oldClrType: typeof(int),
                    oldType: "int",
                    oldDefaultValue: 1);
            }

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Specialties_ClinicId_Id",
                table: "Specialties",
                columns: new[] { "ClinicId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Patients_ClinicId_Id",
                table: "Patients",
                columns: new[] { "ClinicId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Doctors_ClinicId_Id",
                table: "Doctors",
                columns: new[] { "ClinicId", "Id" });

            migrationBuilder.CreateTable(
                name: "ClinicSubscriptions",
                columns: table => new
                {
                    ClinicId = table.Column<int>(type: "int", nullable: false),
                    PlanRevisionId = table.Column<int>(type: "int", nullable: false),
                    ApprovedByUserId = table.Column<int>(type: "int", nullable: false),
                    StartsOn = table.Column<DateOnly>(type: "date", nullable: false),
                    EndsOnExclusive = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicSubscriptions", x => x.ClinicId);
                    table.CheckConstraint("CK_ClinicSubscription_Dates", "[EndsOnExclusive] > [StartsOn]");
                    table.ForeignKey(
                        name: "FK_ClinicSubscriptions_ClinicSubscriptionPlanRevisions_PlanRevisionId",
                        column: x => x.PlanRevisionId,
                        principalTable: "ClinicSubscriptionPlanRevisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicSubscriptions_ClinicTenants_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "ClinicTenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicSubscriptions_Users_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_ClinicId_SpecialtyId",
                table: "Doctors",
                columns: new[] { "ClinicId", "SpecialtyId" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ClinicId_ContactId",
                table: "Appointments",
                columns: new[] { "ClinicId", "ContactId" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ClinicId_DoctorId",
                table: "Appointments",
                columns: new[] { "ClinicId", "DoctorId" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ClinicId_PatientId",
                table: "Appointments",
                columns: new[] { "ClinicId", "PatientId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicSubscriptions_ApprovedByUserId",
                table: "ClinicSubscriptions",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicSubscriptions_PlanRevisionId",
                table: "ClinicSubscriptions",
                column: "PlanRevisionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_ClinicTenants_ClinicId",
                table: "Appointments",
                column: "ClinicId",
                principalTable: "ClinicTenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Contacts_ClinicId_ContactId",
                table: "Appointments",
                columns: new[] { "ClinicId", "ContactId" },
                principalTable: "Contacts",
                principalColumns: new[] { "ClinicId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Doctors_ClinicId_DoctorId",
                table: "Appointments",
                columns: new[] { "ClinicId", "DoctorId" },
                principalTable: "Doctors",
                principalColumns: new[] { "ClinicId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Patients_ClinicId_PatientId",
                table: "Appointments",
                columns: new[] { "ClinicId", "PatientId" },
                principalTable: "Patients",
                principalColumns: new[] { "ClinicId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_ClinicTenants_ClinicId",
                table: "Doctors",
                column: "ClinicId",
                principalTable: "ClinicTenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Specialties_ClinicId_SpecialtyId",
                table: "Doctors",
                columns: new[] { "ClinicId", "SpecialtyId" },
                principalTable: "Specialties",
                principalColumns: new[] { "ClinicId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Specialties_ClinicTenants_ClinicId",
                table: "Specialties",
                column: "ClinicId",
                principalTable: "ClinicTenants",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_ClinicTenants_ClinicId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Contacts_ClinicId_ContactId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Doctors_ClinicId_DoctorId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Appointments_Patients_ClinicId_PatientId",
                table: "Appointments");

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_ClinicTenants_ClinicId",
                table: "Doctors");

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Specialties_ClinicId_SpecialtyId",
                table: "Doctors");

            migrationBuilder.DropForeignKey(
                name: "FK_Specialties_ClinicTenants_ClinicId",
                table: "Specialties");

            migrationBuilder.DropTable(
                name: "ClinicSubscriptions");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Specialties_ClinicId_Id",
                table: "Specialties");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Patients_ClinicId_Id",
                table: "Patients");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Doctors_ClinicId_Id",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_ClinicId_SpecialtyId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_ClinicId_ContactId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_ClinicId_DoctorId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_ClinicId_PatientId",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Specialties");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_SpecialtyId",
                table: "Doctors",
                column: "SpecialtyId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ContactId",
                table: "Appointments",
                column: "ContactId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PatientId",
                table: "Appointments",
                column: "PatientId");

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Contacts_ContactId",
                table: "Appointments",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Doctors_DoctorId",
                table: "Appointments",
                column: "DoctorId",
                principalTable: "Doctors",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Appointments_Patients_PatientId",
                table: "Appointments",
                column: "PatientId",
                principalTable: "Patients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Specialties_SpecialtyId",
                table: "Doctors",
                column: "SpecialtyId",
                principalTable: "Specialties",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
