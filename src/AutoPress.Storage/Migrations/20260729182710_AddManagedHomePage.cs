using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddManagedHomePage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO pages (
                    "WebsiteId", "TitleTr", "TitleEn", "TitlePt", "Slug",
                    "ContentTr", "ContentEn", "ContentPt", "Status", "PublishedAt", "CreatedAt"
                )
                SELECT
                    website."Id",
                    'Retro, Tarih ve Nostaljik Hikayeler',
                    'Retro, History & Vintage Stories',
                    'Histórias Retro, Históricas e Vintage',
                    'home',
                    '{{home_header}}' || E'\n' || '{{categories}}' || E'\n' || '{{articles limit="-1"}}',
                    '{{home_header}}' || E'\n' || '{{categories}}' || E'\n' || '{{articles limit="-1"}}',
                    '{{home_header}}' || E'\n' || '{{categories}}' || E'\n' || '{{articles limit="-1"}}',
                    'Published',
                    NOW(),
                    NOW()
                FROM websites AS website
                ON CONFLICT ("WebsiteId", "Slug") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM pages
                WHERE "Slug" = 'home'
                  AND "WordPressId" IS NULL
                  AND "ContentEn" LIKE '%{{articles limit="-1"}}%';
                """);
        }
    }
}
