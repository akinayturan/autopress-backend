using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class MoveEntitySeoToMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO seo_metadata
                    ("WebsiteId", "EntityType", "EntityId", "LanguageCode", "Title", "Description", "CreatedAt", "UpdatedAt")
                SELECT
                    "WebsiteId",
                    'post',
                    "Id",
                    'en',
                    NULLIF(BTRIM("SeoTitle"), ''),
                    NULLIF(BTRIM("SeoDescription"), ''),
                    "CreatedAt",
                    "UpdatedAt"
                FROM posts
                WHERE NULLIF(BTRIM("SeoTitle"), '') IS NOT NULL
                   OR NULLIF(BTRIM("SeoDescription"), '') IS NOT NULL
                ON CONFLICT ("WebsiteId", "EntityType", "EntityId", "LanguageCode")
                DO UPDATE SET
                    "Title" = COALESCE(EXCLUDED."Title", seo_metadata."Title"),
                    "Description" = COALESCE(EXCLUDED."Description", seo_metadata."Description"),
                    "UpdatedAt" = COALESCE(EXCLUDED."UpdatedAt", CURRENT_TIMESTAMP);

                INSERT INTO seo_metadata
                    ("WebsiteId", "EntityType", "EntityId", "LanguageCode", "Title", "Description", "CanonicalPath", "Robots", "CreatedAt", "UpdatedAt")
                SELECT
                    "WebsiteId",
                    'page',
                    "Id",
                    'en',
                    NULLIF(BTRIM("SeoTitle"), ''),
                    NULLIF(BTRIM("SeoDescription"), ''),
                    NULLIF(BTRIM("CanonicalUrl"), ''),
                    CASE WHEN "NoIndex" THEN 'noindex,follow' ELSE NULL END,
                    "CreatedAt",
                    "UpdatedAt"
                FROM pages
                WHERE NULLIF(BTRIM("SeoTitle"), '') IS NOT NULL
                   OR NULLIF(BTRIM("SeoDescription"), '') IS NOT NULL
                   OR NULLIF(BTRIM("CanonicalUrl"), '') IS NOT NULL
                   OR "NoIndex" = TRUE
                ON CONFLICT ("WebsiteId", "EntityType", "EntityId", "LanguageCode")
                DO UPDATE SET
                    "Title" = COALESCE(EXCLUDED."Title", seo_metadata."Title"),
                    "Description" = COALESCE(EXCLUDED."Description", seo_metadata."Description"),
                    "CanonicalPath" = COALESCE(EXCLUDED."CanonicalPath", seo_metadata."CanonicalPath"),
                    "Robots" = COALESCE(EXCLUDED."Robots", seo_metadata."Robots"),
                    "UpdatedAt" = COALESCE(EXCLUDED."UpdatedAt", CURRENT_TIMESTAMP);
                """);

            migrationBuilder.DropColumn(
                name: "SeoDescription",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "SeoTitle",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "CanonicalUrl",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "NoIndex",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "SeoDescription",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "SeoTitle",
                table: "pages");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SeoDescription",
                table: "posts",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoTitle",
                table: "posts",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CanonicalUrl",
                table: "pages",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NoIndex",
                table: "pages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "SeoDescription",
                table: "pages",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SeoTitle",
                table: "pages",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE posts AS post
                SET
                    "SeoTitle" = metadata."Title",
                    "SeoDescription" = metadata."Description"
                FROM seo_metadata AS metadata
                WHERE metadata."WebsiteId" = post."WebsiteId"
                  AND metadata."EntityType" = 'post'
                  AND metadata."EntityId" = post."Id"
                  AND metadata."LanguageCode" = 'en';

                UPDATE pages AS page
                SET
                    "SeoTitle" = metadata."Title",
                    "SeoDescription" = metadata."Description",
                    "CanonicalUrl" = metadata."CanonicalPath",
                    "NoIndex" = metadata."Robots" LIKE 'noindex%'
                FROM seo_metadata AS metadata
                WHERE metadata."WebsiteId" = page."WebsiteId"
                  AND metadata."EntityType" = 'page'
                  AND metadata."EntityId" = page."Id"
                  AND metadata."LanguageCode" = 'en';
                """);
        }
    }
}
