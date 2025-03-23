using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceCompanyRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CompanyID",
                table: "Devices",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.CreateIndex(
                name: "IX_Devices_CompanyID",
                table: "Devices",
                column: "CompanyID");

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_Companies_CompanyID",
                table: "Devices",
                column: "CompanyID",
                principalTable: "Companies",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Devices_Companies_CompanyID",
                table: "Devices");

            migrationBuilder.DropIndex(
                name: "IX_Devices_CompanyID",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "CompanyID",
                table: "Devices");
        }
    }
}
