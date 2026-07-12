using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLegacyPostSeoFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                update posts
                set "TitleEn" = "Title"
                where ("TitleEn" is null or btrim("TitleEn") = '')
                  and "Title" is not null
                  and btrim("Title") <> '';

                update posts
                set "ContentEn" = "Content"
                where ("ContentEn" is null or btrim("ContentEn") = '')
                  and "Content" is not null
                  and btrim("Content") <> '';
                """);

            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "Excerpt",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "NoIndex",
                table: "posts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                table: "posts",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Excerpt",
                table: "posts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NoIndex",
                table: "posts",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
