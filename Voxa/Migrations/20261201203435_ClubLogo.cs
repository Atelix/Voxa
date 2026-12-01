using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voxa.Migrations
{
    /// <inheritdoc />
    public partial class ClubLogo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClubLogos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    DataUrl = table.Column<string>(type: "text", nullable: false),
                    Version = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClubLogos", x => x.Id);
                });

            // The logo moves to its own table, so reading the settings no longer loads the image.
            migrationBuilder.Sql("""
                INSERT INTO "ClubLogos" ("Id", "DataUrl", "Version")
                SELECT "Id", "LogoDataUrl", gen_random_uuid() FROM "ClubSettings" WHERE "LogoDataUrl" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "LogoDataUrl",
                table: "ClubSettings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LogoDataUrl",
                table: "ClubSettings",
                type: "text",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "ClubSettings" AS s SET "LogoDataUrl" = l."DataUrl" FROM "ClubLogos" AS l WHERE l."Id" = s."Id";
                """);

            migrationBuilder.DropTable(
                name: "ClubLogos");
        }
    }
}
