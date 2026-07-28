using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyPageTitle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE pages
                SET
                    "TitleTr" = COALESCE(NULLIF(BTRIM("TitleTr"), ''), NULLIF(BTRIM(SPLIT_PART("Title", '|', 1)), '')),
                    "TitleEn" = COALESCE(NULLIF(BTRIM("TitleEn"), ''), NULLIF(BTRIM(SPLIT_PART("Title", '|', 2)), ''), NULLIF(BTRIM("Title"), '')),
                    "TitlePt" = COALESCE(NULLIF(BTRIM("TitlePt"), ''), NULLIF(BTRIM(SPLIT_PART("Title", '|', 3)), ''))
                WHERE "Title" IS NOT NULL;
                """);

            migrationBuilder.DropColumn(
                name: "Title",
                table: "pages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "pages",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");
        }
    }
}
