using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicTenantPilot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Patients_Contacts_ContactId",
                table: "Patients");

            migrationBuilder.DropIndex(
                name: "UserNameIndex",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Patients_ContactId",
                table: "Patients");

            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "Patients",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "ClinicId",
                table: "Contacts",
                type: "int",
                nullable: false,
                defaultValue: 1);

            // Give existing rows a legacy clinic without assigning a default to future rows.
            migrationBuilder.AlterColumn<int>(
                name: "ClinicId", table: "Users", type: "int", nullable: true,
                oldClrType: typeof(int), oldType: "int", oldDefaultValue: 1);
            migrationBuilder.AlterColumn<int>(
                name: "ClinicId", table: "Patients", type: "int",
                oldClrType: typeof(int), oldType: "int", oldDefaultValue: 1);
            migrationBuilder.AlterColumn<int>(
                name: "ClinicId", table: "Contacts", type: "int",
                oldClrType: typeof(int), oldType: "int", oldDefaultValue: 1);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Contacts_ClinicId_Id",
                table: "Contacts",
                columns: new[] { "ClinicId", "Id" });

            migrationBuilder.CreateTable(
                name: "ClinicTenants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "varchar(63)", unicode: false, maxLength: 63, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClinicTenants", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "ClinicTenants",
                columns: new[] { "Id", "Name", "Slug" },
                values: new object[] { 1, "Clinic", "legacy" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_ClinicId_NormalizedEmail",
                table: "Users",
                columns: new[] { "ClinicId", "NormalizedEmail" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_ClinicId_NormalizedUserName",
                table: "Users",
                columns: new[] { "ClinicId", "NormalizedUserName" },
                unique: true,
                filter: "[ClinicId] IS NOT NULL AND [NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "PlatformUserNameIndex",
                table: "Users",
                column: "NormalizedUserName",
                unique: true,
                filter: "[ClinicId] IS NULL AND [NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Users",
                column: "NormalizedUserName");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_ClinicId_ContactId",
                table: "Patients",
                columns: new[] { "ClinicId", "ContactId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClinicTenants_Slug",
                table: "ClinicTenants",
                column: "Slug",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Contacts_ClinicTenants_ClinicId",
                table: "Contacts",
                column: "ClinicId",
                principalTable: "ClinicTenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Patients_ClinicTenants_ClinicId",
                table: "Patients",
                column: "ClinicId",
                principalTable: "ClinicTenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Patients_Contacts_ClinicId_ContactId",
                table: "Patients",
                columns: new[] { "ClinicId", "ContactId" },
                principalTable: "Contacts",
                principalColumns: new[] { "ClinicId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_ClinicTenants_ClinicId",
                table: "Users",
                column: "ClinicId",
                principalTable: "ClinicTenants",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF EXISTS (SELECT 1 FROM [ClinicTenants] WHERE [Id] <> 1)
                   OR EXISTS (SELECT 1 FROM [Users] WHERE [ClinicId] IS NULL)
                    THROW 51000, 'Removing the clinic scope would merge clinic or platform data.', 1;
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_Contacts_ClinicTenants_ClinicId",
                table: "Contacts");

            migrationBuilder.DropForeignKey(
                name: "FK_Patients_ClinicTenants_ClinicId",
                table: "Patients");

            migrationBuilder.DropForeignKey(
                name: "FK_Patients_Contacts_ClinicId_ContactId",
                table: "Patients");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_ClinicTenants_ClinicId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "ClinicTenants");

            migrationBuilder.DropIndex(
                name: "IX_Users_ClinicId_NormalizedEmail",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_ClinicId_NormalizedUserName",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "PlatformUserNameIndex",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "UserNameIndex",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Patients_ClinicId_ContactId",
                table: "Patients");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Contacts_ClinicId_Id",
                table: "Contacts");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Patients");

            migrationBuilder.DropColumn(
                name: "ClinicId",
                table: "Contacts");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "Users",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Patients_ContactId",
                table: "Patients",
                column: "ContactId");

            migrationBuilder.AddForeignKey(
                name: "FK_Patients_Contacts_ContactId",
                table: "Patients",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
