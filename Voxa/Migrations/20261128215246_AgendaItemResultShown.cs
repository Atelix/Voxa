using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voxa.Migrations
{
    /// <inheritdoc />
    public partial class AgendaItemResultShown : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ResultShown",
                table: "AgendaItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // A result that is on the hall screen right now was shown.
            migrationBuilder.Sql(
                """
                UPDATE "AgendaItems" SET "ResultShown" = TRUE
                WHERE "Id" IN (SELECT "ScreenItemId" FROM "Meetings" WHERE "ScreenItemId" IS NOT NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ResultShown",
                table: "AgendaItems");
        }
    }
}
