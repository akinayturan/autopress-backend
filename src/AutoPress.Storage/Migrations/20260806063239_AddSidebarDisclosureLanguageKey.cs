using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddSidebarDisclosureLanguageKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO language_keys ("Key", "Description", "CreatedAt")
                VALUES (
                    'SIDEBAR_DISCLOSURE',
                    'Public disclosure shown in the sidebar about the cultural archive purpose and the use of artificial intelligence.',
                    CURRENT_TIMESTAMP
                )
                ON CONFLICT ("Key") DO UPDATE
                SET "Description" = EXCLUDED."Description",
                    "UpdatedAt" = CURRENT_TIMESTAMP;

                INSERT INTO language_values ("LanguageId", "Key", "Value", "CreatedAt")
                SELECT
                    language."Id",
                    'SIDEBAR_DISCLOSURE',
                    CASE
                        WHEN LOWER(language."LanguageCode") = 'tr' THEN 'Eski Pano içerikleri genel bilgilendirme ve kültürel arşiv amacı taşır. İçeriklerin ve görsellerin hazırlanmasında yapay zekâ araçlarından da yararlanılmaktadır.'
                        WHEN LOWER(language."LanguageCode") LIKE 'pt%' THEN 'O conteúdo do Eski Pano tem fins informativos e de arquivo cultural. Ferramentas de inteligência artificial também são utilizadas na produção de conteúdos e imagens.'
                        ELSE 'Eski Pano content is shared for general information and cultural archive purposes. Artificial intelligence tools are also used in the production of content and visuals.'
                    END,
                    CURRENT_TIMESTAMP
                FROM languages AS language
                WHERE LOWER(language."LanguageCode") IN ('en', 'tr')
                   OR LOWER(language."LanguageCode") LIKE 'pt%'
                ON CONFLICT ("LanguageId", "Key") DO UPDATE
                SET "Value" = EXCLUDED."Value",
                    "UpdatedAt" = CURRENT_TIMESTAMP;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM language_values
                WHERE "Key" = 'SIDEBAR_DISCLOSURE';

                DELETE FROM language_keys
                WHERE "Key" = 'SIDEBAR_DISCLOSURE';
                """);
        }
    }
}
