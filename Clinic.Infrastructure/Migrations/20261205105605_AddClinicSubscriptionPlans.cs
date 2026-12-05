using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicSubscriptionPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "RequestedPlanRevisionId",
                table: "ClinicCreationRequests",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ClinicSubscriptionPlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurrentRevision = table.Column<int>(type: "int", nullable: false),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicSubscriptionPlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ClinicSubscriptionPlanRevisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlanId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Period = table.Column<int>(type: "int", nullable: false),
                    Modules = table.Column<int>(type: "int", nullable: false),
                    GraceDays = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicSubscriptionPlanRevisions", x => x.Id);
                    table.CheckConstraint("CK_ClinicPlanRevision_Grace", "[GraceDays] BETWEEN 0 AND 365");
                    table.CheckConstraint("CK_ClinicPlanRevision_Modules", "[Modules] BETWEEN 1 AND 31");
                    table.CheckConstraint("CK_ClinicPlanRevision_Period", "[Period] IN (1, 2)");
                    table.CheckConstraint("CK_ClinicPlanRevision_Price", "[Price] >= 0");
                    table.ForeignKey(
                        name: "FK_ClinicSubscriptionPlanRevisions_ClinicSubscriptionPlans_PlanId",
                        column: x => x.PlanId,
                        principalTable: "ClinicSubscriptionPlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicCreationRequests_RequestedPlanRevisionId",
                table: "ClinicCreationRequests",
                column: "RequestedPlanRevisionId");

            migrationBuilder.CreateIndex(
                name: "IX_ClinicSubscriptionPlanRevisions_PlanId_Revision",
                table: "ClinicSubscriptionPlanRevisions",
                columns: new[] { "PlanId", "Revision" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ClinicCreationRequests_ClinicSubscriptionPlanRevisions_RequestedPlanRevisionId",
                table: "ClinicCreationRequests",
                column: "RequestedPlanRevisionId",
                principalTable: "ClinicSubscriptionPlanRevisions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClinicCreationRequests_ClinicSubscriptionPlanRevisions_RequestedPlanRevisionId",
                table: "ClinicCreationRequests");

            migrationBuilder.DropTable(
                name: "ClinicSubscriptionPlanRevisions");

            migrationBuilder.DropTable(
                name: "ClinicSubscriptionPlans");

            migrationBuilder.DropIndex(
                name: "IX_ClinicCreationRequests_RequestedPlanRevisionId",
                table: "ClinicCreationRequests");

            migrationBuilder.DropColumn(
                name: "RequestedPlanRevisionId",
                table: "ClinicCreationRequests");
        }
    }
}
