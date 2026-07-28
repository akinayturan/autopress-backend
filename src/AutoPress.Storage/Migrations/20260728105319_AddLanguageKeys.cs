using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddLanguageKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "language_keys",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_language_keys", x => x.Key);
                });

            migrationBuilder.Sql("""
                INSERT INTO language_keys ("Key", "Description", "CreatedAt")
                SELECT DISTINCT "Key", NULL, CURRENT_TIMESTAMP
                FROM language_values
                ON CONFLICT ("Key") DO NOTHING;

                INSERT INTO language_keys ("Key", "Description", "CreatedAt")
                VALUES
                    ('NAME', 'Display label for name fields.', CURRENT_TIMESTAMP),
                    ('TITLE', 'Display label for title fields.', CURRENT_TIMESTAMP),
                    ('CONTENT', 'Display label for content fields.', CURRENT_TIMESTAMP),
                    ('STATUS', 'Display label for status fields.', CURRENT_TIMESTAMP),
                    ('PROMPT_CONTENT', 'Display label for prompt template content.', CURRENT_TIMESTAMP),
                    ('PAGINATION', 'Accessible label for pagination navigation.', CURRENT_TIMESTAMP),
                    ('POSTS', 'Label for post collections and pagination totals.', CURRENT_TIMESTAMP),
                    ('FIRST', 'Label for the first pagination page.', CURRENT_TIMESTAMP),
                    ('PREVIOUS', 'Label for the previous pagination page.', CURRENT_TIMESTAMP),
                    ('NEXT', 'Label for the next pagination page.', CURRENT_TIMESTAMP),
                    ('LAST', 'Label for the last pagination page.', CURRENT_TIMESTAMP),
                    ('CATEGORIES', 'Label for category collections.', CURRENT_TIMESTAMP),
                    ('TAGS', 'Label for tag collections.', CURRENT_TIMESTAMP),
                    ('ARCHIVES', 'Label for archive collections.', CURRENT_TIMESTAMP),
                    ('SEARCH', 'Label for post search.', CURRENT_TIMESTAMP),
                    ('ALL_POSTS', 'Label for the complete post collection.', CURRENT_TIMESTAMP),
                    ('NO_POSTS', 'Empty-state label for post collections.', CURRENT_TIMESTAMP)
                ON CONFLICT ("Key") DO UPDATE
                SET "Description" = EXCLUDED."Description";
                """);

            migrationBuilder.CreateIndex(
                name: "IX_language_values_Key",
                table: "language_values",
                column: "Key");

            migrationBuilder.AddForeignKey(
                name: "FK_language_values_language_keys_Key",
                table: "language_values",
                column: "Key",
                principalTable: "language_keys",
                principalColumn: "Key",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_language_values_language_keys_Key",
                table: "language_values");

            migrationBuilder.DropTable(
                name: "language_keys");

            migrationBuilder.DropIndex(
                name: "IX_language_values_Key",
                table: "language_values");
        }
    }
}
