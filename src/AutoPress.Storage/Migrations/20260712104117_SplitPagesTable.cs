using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class SplitPagesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WordPressId = table.Column<long>(type: "bigint", nullable: true),
                    Title = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    TitleTr = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TitleEn = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    TitlePt = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Slug = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false),
                    ContentTr = table.Column<string>(type: "text", nullable: true),
                    ContentEn = table.Column<string>(type: "text", nullable: true),
                    ContentPt = table.Column<string>(type: "text", nullable: true),
                    Excerpt = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SeoTitle = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    SeoDescription = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CanonicalUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    NoIndex = table.Column<bool>(type: "boolean", nullable: false),
                    FeaturedImageId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pages_media_files_FeaturedImageId",
                        column: x => x.FeaturedImageId,
                        principalTable: "media_files",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.Sql("""
                insert into pages (
                    "WordPressId", "Title", "TitleTr", "TitleEn", "TitlePt", "Slug",
                    "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
                    "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "FeaturedImageId", "CreatedAt", "UpdatedAt"
                )
                select
                    "WordPressId", "Title", "TitleTr", "TitleEn", "TitlePt", "Slug",
                    "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
                    "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "FeaturedImageId", "CreatedAt", "UpdatedAt"
                from posts
                where "PostType" = 'page';
                """);

            migrationBuilder.Sql("""
                delete from posts
                where "PostType" = 'page';
                """);

            migrationBuilder.CreateIndex(
                name: "IX_pages_FeaturedImageId",
                table: "pages",
                column: "FeaturedImageId");

            migrationBuilder.CreateIndex(
                name: "IX_pages_Slug",
                table: "pages",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pages_WordPressId",
                table: "pages",
                column: "WordPressId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                insert into posts (
                    "WordPressId", "PostType", "Title", "TitleTr", "TitleEn", "TitlePt", "SubtitleTr", "SubtitleEn", "SubtitlePt",
                    "Slug", "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
                    "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "FeaturedImageId", "CreatedAt", "UpdatedAt"
                )
                select
                    "WordPressId", 'page', "Title", "TitleTr", "TitleEn", "TitlePt", null, null, null,
                    "Slug", "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
                    "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "FeaturedImageId", "CreatedAt", "UpdatedAt"
                from pages;
                """);

            migrationBuilder.DropTable(
                name: "pages");
        }
    }
}
