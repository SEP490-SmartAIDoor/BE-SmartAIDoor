using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class update03 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeviceAssignments_Devices_DeviceID",
                table: "DeviceAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_DeviceAssignments_Gates_GateID",
                table: "DeviceAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_GateAssignments_Gates_GateID",
                table: "GateAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_GateAssignments_Rooms_RoomID",
                table: "GateAssignments");

            migrationBuilder.DropForeignKey(
                name: "FK_Gates_Rooms_RoomId",
                table: "Gates");

            migrationBuilder.DropIndex(
                name: "IX_Gates_RoomId",
                table: "Gates");

            migrationBuilder.DropPrimaryKey(
                name: "PK_GateAssignments",
                table: "GateAssignments");

            migrationBuilder.DropPrimaryKey(
                name: "PK_DeviceAssignments",
                table: "DeviceAssignments");

            migrationBuilder.DropColumn(
                name: "RoomId",
                table: "Gates");

            migrationBuilder.RenameTable(
                name: "GateAssignments",
                newName: "RoomGates");

            migrationBuilder.RenameTable(
                name: "DeviceAssignments",
                newName: "GateDevices");

            migrationBuilder.RenameIndex(
                name: "IX_GateAssignments_RoomID",
                table: "RoomGates",
                newName: "IX_RoomGates_RoomID");

            migrationBuilder.RenameIndex(
                name: "IX_GateAssignments_GateID",
                table: "RoomGates",
                newName: "IX_RoomGates_GateID");

            migrationBuilder.RenameIndex(
                name: "IX_DeviceAssignments_GateID",
                table: "GateDevices",
                newName: "IX_GateDevices_GateID");

            migrationBuilder.RenameIndex(
                name: "IX_DeviceAssignments_DeviceID",
                table: "GateDevices",
                newName: "IX_GateDevices_DeviceID");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RoomGates",
                table: "RoomGates",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_GateDevices",
                table: "GateDevices",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_GateDevices_Devices_DeviceID",
                table: "GateDevices",
                column: "DeviceID",
                principalTable: "Devices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GateDevices_Gates_GateID",
                table: "GateDevices",
                column: "GateID",
                principalTable: "Gates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RoomGates_Gates_GateID",
                table: "RoomGates",
                column: "GateID",
                principalTable: "Gates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RoomGates_Rooms_RoomID",
                table: "RoomGates",
                column: "RoomID",
                principalTable: "Rooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GateDevices_Devices_DeviceID",
                table: "GateDevices");

            migrationBuilder.DropForeignKey(
                name: "FK_GateDevices_Gates_GateID",
                table: "GateDevices");

            migrationBuilder.DropForeignKey(
                name: "FK_RoomGates_Gates_GateID",
                table: "RoomGates");

            migrationBuilder.DropForeignKey(
                name: "FK_RoomGates_Rooms_RoomID",
                table: "RoomGates");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RoomGates",
                table: "RoomGates");

            migrationBuilder.DropPrimaryKey(
                name: "PK_GateDevices",
                table: "GateDevices");

            migrationBuilder.RenameTable(
                name: "RoomGates",
                newName: "GateAssignments");

            migrationBuilder.RenameTable(
                name: "GateDevices",
                newName: "DeviceAssignments");

            migrationBuilder.RenameIndex(
                name: "IX_RoomGates_RoomID",
                table: "GateAssignments",
                newName: "IX_GateAssignments_RoomID");

            migrationBuilder.RenameIndex(
                name: "IX_RoomGates_GateID",
                table: "GateAssignments",
                newName: "IX_GateAssignments_GateID");

            migrationBuilder.RenameIndex(
                name: "IX_GateDevices_GateID",
                table: "DeviceAssignments",
                newName: "IX_DeviceAssignments_GateID");

            migrationBuilder.RenameIndex(
                name: "IX_GateDevices_DeviceID",
                table: "DeviceAssignments",
                newName: "IX_DeviceAssignments_DeviceID");

            migrationBuilder.AddColumn<Guid>(
                name: "RoomId",
                table: "Gates",
                type: "char(36)",
                nullable: true,
                collation: "ascii_general_ci");

            migrationBuilder.AddPrimaryKey(
                name: "PK_GateAssignments",
                table: "GateAssignments",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_DeviceAssignments",
                table: "DeviceAssignments",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Gates_RoomId",
                table: "Gates",
                column: "RoomId");

            migrationBuilder.AddForeignKey(
                name: "FK_DeviceAssignments_Devices_DeviceID",
                table: "DeviceAssignments",
                column: "DeviceID",
                principalTable: "Devices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_DeviceAssignments_Gates_GateID",
                table: "DeviceAssignments",
                column: "GateID",
                principalTable: "Gates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GateAssignments_Gates_GateID",
                table: "GateAssignments",
                column: "GateID",
                principalTable: "Gates",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_GateAssignments_Rooms_RoomID",
                table: "GateAssignments",
                column: "RoomID",
                principalTable: "Rooms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Gates_Rooms_RoomId",
                table: "Gates",
                column: "RoomId",
                principalTable: "Rooms",
                principalColumn: "Id");
        }
    }
}
