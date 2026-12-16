using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace AutoPress.Storage.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261216151000_RemoveLegacyGlobalContentKeys")]
public sealed class RemoveLegacyGlobalContentKeys : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Databases restored from the legacy schema can retain these constraints
        // even after the site-scoped unique indexes have been installed.
        migrationBuilder.Sql("""
            SET LOCAL lock_timeout = '5s';
            DO $$
            DECLARE
                expected text;
            BEGIN
                FOREACH expected IN ARRAY ARRAY[
                    'IX_categories_WebsiteId_Slug', 'IX_categories_WebsiteId_WordPressId',
                    'IX_media_files_WebsiteId_WordPressId',
                    'IX_posts_WebsiteId_Slug', 'IX_posts_WebsiteId_WordPressId',
                    'IX_tags_WebsiteId_Slug', 'IX_tags_WebsiteId_WordPressId'
                ]
                LOOP
                    IF NOT EXISTS (
                        SELECT 1 FROM pg_index i
                        JOIN pg_class c ON c.oid = i.indexrelid
                        JOIN pg_namespace n ON n.oid = c.relnamespace
                        WHERE n.nspname = 'public' AND c.relname = expected
                          AND i.indisunique AND i.indisvalid
                    ) THEN
                        RAISE EXCEPTION 'Missing valid site-scoped index: %', expected;
                    END IF;
                END LOOP;
            END $$;

            ALTER TABLE public.categories DROP CONSTRAINT IF EXISTS "categories_Slug_key",
                                          DROP CONSTRAINT IF EXISTS "categories_WordPressId_key";
            ALTER TABLE public.media_files DROP CONSTRAINT IF EXISTS "media_files_WordPressId_key";
            ALTER TABLE public.posts DROP CONSTRAINT IF EXISTS "posts_Slug_key",
                                     DROP CONSTRAINT IF EXISTS "posts_WordPressId_key";
            ALTER TABLE public.tags DROP CONSTRAINT IF EXISTS "tags_Slug_key",
                                    DROP CONSTRAINT IF EXISTS "tags_WordPressId_key";
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // These constraints were never part of the current EF model. Restoring
        // them would reject valid duplicates across different sites.
    }
}
