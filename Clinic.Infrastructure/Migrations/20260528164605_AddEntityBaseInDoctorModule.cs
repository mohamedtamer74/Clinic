using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinic.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEntityBaseInDoctorModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreateDate",
                table: "Doctors",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "CreatedById",
                table: "Doctors",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastAction",
                table: "Doctors",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ModifiedDate",
                table: "Doctors",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ModifiedUserId",
                table: "Doctors",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_CreatedById",
                table: "Doctors",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_LastAction",
                table: "Doctors",
                column: "LastAction");

            migrationBuilder.CreateIndex(
                name: "IX_Doctors_ModifiedUserId",
                table: "Doctors",
                column: "ModifiedUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Users_CreatedById",
                table: "Doctors",
                column: "CreatedById",
                principalTable: "Users",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Doctors_Users_ModifiedUserId",
                table: "Doctors",
                column: "ModifiedUserId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Users_CreatedById",
                table: "Doctors");

            migrationBuilder.DropForeignKey(
                name: "FK_Doctors_Users_ModifiedUserId",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_CreatedById",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_LastAction",
                table: "Doctors");

            migrationBuilder.DropIndex(
                name: "IX_Doctors_ModifiedUserId",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "CreateDate",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "CreatedById",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "LastAction",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "ModifiedDate",
                table: "Doctors");

            migrationBuilder.DropColumn(
                name: "ModifiedUserId",
                table: "Doctors");
        }
    }
}
