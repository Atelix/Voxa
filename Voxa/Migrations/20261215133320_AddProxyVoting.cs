using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voxa.Migrations
{
    /// <inheritdoc />
    public partial class AddProxyVoting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProxyHolderId",
                table: "Voters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProxyMaxPerHolder",
                table: "ClubSettings",
                type: "integer",
                nullable: false,
                // Clubs that already exist allow one proxy per member, as a new club does; the board can change it.
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_Voters_ProxyHolderId",
                table: "Voters",
                column: "ProxyHolderId");

            migrationBuilder.AddForeignKey(
                name: "FK_Voters_Voters_ProxyHolderId",
                table: "Voters",
                column: "ProxyHolderId",
                principalTable: "Voters",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Voters_Voters_ProxyHolderId",
                table: "Voters");

            migrationBuilder.DropIndex(
                name: "IX_Voters_ProxyHolderId",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "ProxyHolderId",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "ProxyMaxPerHolder",
                table: "ClubSettings");
        }
    }
}
