using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClinicCreationRequests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClinicName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OwnerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OwnerEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    OwnerPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedClinicId = table.Column<int>(type: "int", nullable: true),
                    ApprovedByUserId = table.Column<int>(type: "int", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicCreationRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClinicCreationRequests_ClinicTenants_ApprovedClinicId",
                        column: x => x.ApprovedClinicId,
                        principalTable: "ClinicTenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicCreationRequests_Users_ApprovedByUserId",
                        column: x => x.ApprovedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClinicOwnerInvitations",
                columns: table => new
                {
                    ClinicId = table.Column<int>(type: "int", nullable: false),
                    OwnerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OwnerEmail = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    OwnerPhone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    IssuedByUserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    ExpiresAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ActivatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicOwnerInvitations", x => x.ClinicId);
                    table.ForeignKey(
                        name: "FK_ClinicOwnerInvitations_ClinicTenants_ClinicId",
                        column: x => x.ClinicId,
                        principalTable: "ClinicTenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClinicOwnerInvitations_Users_IssuedByUserId",
                        column: x => x.IssuedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicCreationRequests_ApprovedAtUtc_SubmittedAtUtc",
                table: "ClinicCreationRequests",
                columns: new[] { "ApprovedAtUtc", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicCreationRequests_ApprovedByUserId",
                table: "ClinicCreationRequests",
                column: "ApprovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicCreationRequests_ApprovedClinicId",
                table: "ClinicCreationRequests",
                column: "ApprovedClinicId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicOwnerInvitations_IssuedByUserId",
                table: "ClinicOwnerInvitations",
                column: "IssuedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClinicCreationRequests");

            migrationBuilder.DropTable(
                name: "ClinicOwnerInvitations");
        }
    }
}
