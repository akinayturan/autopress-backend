using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class LocalizeCategoryTitleAndContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContentEn",
                table: "categories",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentPt",
                table: "categories",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContentTr",
                table: "categories",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleEn",
                table: "categories",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitlePt",
                table: "categories",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TitleTr",
                table: "categories",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE categories
                SET
                    "TitleTr" = COALESCE(NULLIF(BTRIM(SPLIT_PART("Name", ' / ', 1)), ''), NULLIF(BTRIM("Name"), '')),
                    "TitleEn" = COALESCE(NULLIF(BTRIM(SPLIT_PART("Name", ' / ', 2)), ''), NULLIF(BTRIM("Name"), '')),
                    "TitlePt" = COALESCE(NULLIF(BTRIM(SPLIT_PART("Name", ' / ', 3)), ''), NULLIF(BTRIM("Name"), '')),
                    "ContentTr" = COALESCE(NULLIF(BTRIM(SPLIT_PART("Description", '/', 1)), ''), NULLIF(BTRIM("Description"), '')),
                    "ContentEn" = COALESCE(NULLIF(BTRIM(SPLIT_PART("Description", '/', 2)), ''), NULLIF(BTRIM("Description"), '')),
                    "ContentPt" = COALESCE(NULLIF(BTRIM(SPLIT_PART("Description", '/', 3)), ''), NULLIF(BTRIM("Description"), ''));
                """);

            migrationBuilder.DropColumn(
                name: "Name",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "categories");

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "categories",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "categories",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE categories
                SET
                    "Name" = COALESCE("TitleTr", "TitleEn", "TitlePt", ''),
                    "Description" = COALESCE("ContentTr", "ContentEn", "ContentPt");
                """);

            migrationBuilder.DropColumn(name: "ContentEn", table: "categories");
            migrationBuilder.DropColumn(name: "ContentPt", table: "categories");
            migrationBuilder.DropColumn(name: "ContentTr", table: "categories");
            migrationBuilder.DropColumn(name: "TitleEn", table: "categories");
            migrationBuilder.DropColumn(name: "TitlePt", table: "categories");
            migrationBuilder.DropColumn(name: "TitleTr", table: "categories");
        }
    }
}
