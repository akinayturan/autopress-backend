using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class LinkSeoMetadataToLanguages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_seo_metadata_WebsiteId_EntityType_EntityId_LanguageCode",
                table: "seo_metadata");

            migrationBuilder.AddColumn<long>(
                name: "LanguageId",
                table: "seo_metadata",
                type: "bigint",
                nullable: true);

            migrationBuilder.Sql(
                """
                INSERT INTO languages
                    ("Enabled", "Priority", "Name", "LanguageName", "LanguageCode", "CreatedAt")
                SELECT
                    TRUE,
                    1000,
                    UPPER(source."LanguageCode"),
                    UPPER(source."LanguageCode"),
                    LOWER(source."LanguageCode"),
                    CURRENT_TIMESTAMP
                FROM (
                    SELECT DISTINCT "LanguageCode"
                    FROM seo_metadata
                ) AS source
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM languages AS language
                    WHERE LOWER(language."LanguageCode") = LOWER(source."LanguageCode")
                );

                UPDATE seo_metadata AS metadata
                SET "LanguageId" = language."Id"
                FROM languages AS language
                WHERE LOWER(language."LanguageCode") = LOWER(metadata."LanguageCode");
                """);

            migrationBuilder.AlterColumn<long>(
                name: "LanguageId",
                table: "seo_metadata",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "LanguageCode",
                table: "seo_metadata");

            migrationBuilder.CreateIndex(
                name: "IX_seo_metadata_LanguageId",
                table: "seo_metadata",
                column: "LanguageId");

            migrationBuilder.CreateIndex(
                name: "IX_seo_metadata_WebsiteId_EntityType_EntityId_LanguageId",
                table: "seo_metadata",
                columns: new[] { "WebsiteId", "EntityType", "EntityId", "LanguageId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_seo_metadata_languages_LanguageId",
                table: "seo_metadata",
                column: "LanguageId",
                principalTable: "languages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_seo_metadata_languages_LanguageId",
                table: "seo_metadata");

            migrationBuilder.DropIndex(
                name: "IX_seo_metadata_LanguageId",
                table: "seo_metadata");

            migrationBuilder.DropIndex(
                name: "IX_seo_metadata_WebsiteId_EntityType_EntityId_LanguageId",
                table: "seo_metadata");

            migrationBuilder.AddColumn<string>(
                name: "LanguageCode",
                table: "seo_metadata",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE seo_metadata AS metadata
                SET "LanguageCode" = language."LanguageCode"
                FROM languages AS language
                WHERE language."Id" = metadata."LanguageId";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "LanguageCode",
                table: "seo_metadata",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "LanguageId",
                table: "seo_metadata");

            migrationBuilder.CreateIndex(
                name: "IX_seo_metadata_WebsiteId_EntityType_EntityId_LanguageCode",
                table: "seo_metadata",
                columns: new[] { "WebsiteId", "EntityType", "EntityId", "LanguageCode" },
                unique: true);
        }
    }
}
