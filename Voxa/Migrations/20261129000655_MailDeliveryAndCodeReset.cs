using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voxa.Migrations
{
    /// <inheritdoc />
    public partial class MailDeliveryAndCodeReset : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MailDelivery",
                table: "Voters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "MailError",
                table: "Voters",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MailReference",
                table: "Voters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VotingCodeId",
                table: "Voters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CodesReset",
                table: "Meetings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Voters_MailReference",
                table: "Voters",
                column: "MailReference");

            migrationBuilder.CreateIndex(
                name: "IX_Voters_VotingCodeId",
                table: "Voters",
                column: "VotingCodeId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Voters_VotingCodes_VotingCodeId",
                table: "Voters",
                column: "VotingCodeId",
                principalTable: "VotingCodes",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Voters_VotingCodes_VotingCodeId",
                table: "Voters");

            migrationBuilder.DropIndex(
                name: "IX_Voters_MailReference",
                table: "Voters");

            migrationBuilder.DropIndex(
                name: "IX_Voters_VotingCodeId",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "MailDelivery",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "MailError",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "MailReference",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "VotingCodeId",
                table: "Voters");

            migrationBuilder.DropColumn(
                name: "CodesReset",
                table: "Meetings");
        }
    }
}
