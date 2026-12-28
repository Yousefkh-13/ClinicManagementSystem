using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClinicManagementSystem.Migrations;

/// <inheritdoc />
public partial class _20261228220939_AddAppointmentUpdatedBy : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "UpdatedByUserId",
            table: "Appointments",
            type: "nvarchar(450)",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Appointments_UpdatedByUserId",
            table: "Appointments",
            column: "UpdatedByUserId");

        migrationBuilder.AddForeignKey(
            name: "FK_Appointments_AspNetUsers_UpdatedByUserId",
            table: "Appointments",
            column: "UpdatedByUserId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Appointments_AspNetUsers_UpdatedByUserId",
            table: "Appointments");

        migrationBuilder.DropIndex(
            name: "IX_Appointments_UpdatedByUserId",
            table: "Appointments");

        migrationBuilder.DropColumn(
            name: "UpdatedByUserId",
            table: "Appointments");
    }
}
