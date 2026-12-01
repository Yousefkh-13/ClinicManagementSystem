using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagementSystem.Migrations;

/// <inheritdoc />
public partial class _20261128183002_AddIdentity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_Users_CreatedByUserId",
            table: "Appointments");

        migrationBuilder.DropForeignKey(
            name: "FK_Doctors_Users_UserId",
            table: "Doctors");

        migrationBuilder.DropTable(
            name: "Users");

        migrationBuilder.AlterColumn<string>(
            name: "UserId",
            table: "Doctors",
            type: "nvarchar(450)",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AlterColumn<string>(
            name: "CreatedByUserId",
            table: "Appointments",
            type: "nvarchar(450)",
            nullable: false,
            oldClrType: typeof(int),
            oldType: "int");

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_AspNetUsers_CreatedByUserId",
            table: "Appointments",
            column: "CreatedByUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Doctors_AspNetUsers_UserId",
            table: "Doctors",
            column: "UserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_AspNetUsers_CreatedByUserId",
            table: "Appointments");

        migrationBuilder.DropForeignKey(
            name: "FK_Doctors_AspNetUsers_UserId",
            table: "Doctors");

        migrationBuilder.AlterColumn<int>(
            name: "UserId",
            table: "Doctors",
            type: "int",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(450)");

        migrationBuilder.AlterColumn<int>(
            name: "CreatedByUserId",
            table: "Appointments",
            type: "int",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(450)");

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_Users_CreatedByUserId",
            table: "Appointments",
            column: "CreatedByUserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Doctors_Users_UserId",
            table: "Doctors",
            column: "UserId",
            principalTable: "Users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
