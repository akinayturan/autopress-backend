using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyPageContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE pages
                SET
                    "ContentEn" = NULLIF(NULLIF(BTRIM("ContentEn"), ''), '-'),
                    "ContentTr" = NULLIF(NULLIF(BTRIM("ContentTr"), ''), '-'),
                    "ContentPt" = NULLIF(NULLIF(BTRIM("ContentPt"), ''), '-');
                
                UPDATE pages
                SET "ContentEn" = "Content"
                WHERE "ContentEn" IS NULL
                  AND NULLIF(BTRIM("Content"), '') IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "Content",
                table: "pages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Content",
                table: "pages",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE pages
                SET "Content" = COALESCE("ContentEn", "ContentTr", "ContentPt", '');
                """);
        }
    }
}
