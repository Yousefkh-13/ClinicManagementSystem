using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagementSystem.Migrations;

/// <inheritdoc />
public partial class _20261201024024_AddApplicationUserOTP : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ApplicationUserOTPs",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                OTP = table.Column<string>(type: "nvarchar(max)", nullable: false),
                IsUsed = table.Column<bool>(type: "bit", nullable: false),
                ValidTo = table.Column<DateTime>(type: "datetime2", nullable: false),
                ApplicationUserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                CreateAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdateAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApplicationUserOTPs", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApplicationUserOTPs_AspNetUsers_ApplicationUserId",
                    column: x => x.ApplicationUserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ApplicationUserOTPs_ApplicationUserId",
            table: "ApplicationUserOTPs",
            column: "ApplicationUserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ApplicationUserOTPs");
    }
}
