using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyPostTitleAndContent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE posts
                SET "TitleEn" = "Title"
                WHERE ("TitleEn" IS NULL OR btrim("TitleEn") = '')
                  AND btrim("Title") <> '';

                UPDATE posts
                SET "ContentEn" = "Content"
                WHERE ("ContentEn" IS NULL OR btrim("ContentEn") = '')
                  AND btrim("Content") <> '';
                """);

            migrationBuilder.DropColumn(
                name: "Content",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "posts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Content",
                table: "posts",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "posts",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE posts
                SET "Title" = COALESCE("TitleEn", "TitleTr", "TitlePt", "Slug"),
                    "Content" = COALESCE("ContentEn", "ContentTr", "ContentPt", '');
                """);
        }
    }
}
