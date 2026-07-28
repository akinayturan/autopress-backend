using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddWebsites : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "websites",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Slug = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Domain = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DefaultLanguageCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    GoogleAnalyticsId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    GoogleSiteVerification = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    YandexVerification = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    LogoMediaFileId = table.Column<long>(type: "bigint", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsDefault = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_websites", x => x.Id);
                    table.ForeignKey(
                        name: "FK_websites_media_files_LogoMediaFileId",
                        column: x => x.LogoMediaFileId,
                        principalTable: "media_files",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "websites",
                columns: new[] { "Id", "Name", "Slug", "Domain", "DefaultLanguageCode", "GoogleAnalyticsId", "IsActive", "IsDefault", "CreatedAt" },
                values: new object[] { 1L, "Eski Pano", "eskipano", "eskipano.com", "en", "G-64Z0WSB16W", true, true, DateTimeOffset.UnixEpoch });

            migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('websites', 'Id'), (SELECT MAX(\"Id\") FROM websites));");

            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_tags_Slug\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_tags_WordPressId\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_prompts_Key\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_prompt_inputs_PromptDate_PromptOrder\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_posts_Slug\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_posts_WordPressId\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_pages_Slug\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_pages_WordPressId\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_media_files_WordPressId\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_categories_Slug\";");
            migrationBuilder.Sql("DROP INDEX IF EXISTS \"IX_categories_WordPressId\"");

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "tags",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "social_publications",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "prompts",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "prompt_posts",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "prompt_inputs",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "posts",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "pages",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "media_files",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "WebsiteId",
                table: "categories",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.CreateIndex(
                name: "IX_tags_WebsiteId_Slug",
                table: "tags",
                columns: new[] { "WebsiteId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tags_WebsiteId_WordPressId",
                table: "tags",
                columns: new[] { "WebsiteId", "WordPressId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_social_publications_WebsiteId",
                table: "social_publications",
                column: "WebsiteId");

            migrationBuilder.CreateIndex(
                name: "IX_prompts_WebsiteId_Key",
                table: "prompts",
                columns: new[] { "WebsiteId", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_prompt_posts_WebsiteId",
                table: "prompt_posts",
                column: "WebsiteId");

            migrationBuilder.CreateIndex(
                name: "IX_prompt_inputs_WebsiteId_PromptDate_PromptOrder",
                table: "prompt_inputs",
                columns: new[] { "WebsiteId", "PromptDate", "PromptOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_posts_WebsiteId_Slug",
                table: "posts",
                columns: new[] { "WebsiteId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_posts_WebsiteId_WordPressId",
                table: "posts",
                columns: new[] { "WebsiteId", "WordPressId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pages_WebsiteId_Slug",
                table: "pages",
                columns: new[] { "WebsiteId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pages_WebsiteId_WordPressId",
                table: "pages",
                columns: new[] { "WebsiteId", "WordPressId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_media_files_WebsiteId_WordPressId",
                table: "media_files",
                columns: new[] { "WebsiteId", "WordPressId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categories_WebsiteId_Slug",
                table: "categories",
                columns: new[] { "WebsiteId", "Slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categories_WebsiteId_WordPressId",
                table: "categories",
                columns: new[] { "WebsiteId", "WordPressId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_websites_Domain",
                table: "websites",
                column: "Domain",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_websites_IsDefault",
                table: "websites",
                column: "IsDefault",
                unique: true,
                filter: "\"IsDefault\" = TRUE");

            migrationBuilder.CreateIndex(
                name: "IX_websites_LogoMediaFileId",
                table: "websites",
                column: "LogoMediaFileId");

            migrationBuilder.CreateIndex(
                name: "IX_websites_Slug",
                table: "websites",
                column: "Slug",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_categories_websites_WebsiteId",
                table: "categories",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_media_files_websites_WebsiteId",
                table: "media_files",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_pages_websites_WebsiteId",
                table: "pages",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_posts_websites_WebsiteId",
                table: "posts",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_inputs_websites_WebsiteId",
                table: "prompt_inputs",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_posts_websites_WebsiteId",
                table: "prompt_posts",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_prompts_websites_WebsiteId",
                table: "prompts",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_social_publications_websites_WebsiteId",
                table: "social_publications",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_tags_websites_WebsiteId",
                table: "tags",
                column: "WebsiteId",
                principalTable: "websites",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_categories_websites_WebsiteId",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "FK_media_files_websites_WebsiteId",
                table: "media_files");

            migrationBuilder.DropForeignKey(
                name: "FK_pages_websites_WebsiteId",
                table: "pages");

            migrationBuilder.DropForeignKey(
                name: "FK_posts_websites_WebsiteId",
                table: "posts");

            migrationBuilder.DropForeignKey(
                name: "FK_prompt_inputs_websites_WebsiteId",
                table: "prompt_inputs");

            migrationBuilder.DropForeignKey(
                name: "FK_prompt_posts_websites_WebsiteId",
                table: "prompt_posts");

            migrationBuilder.DropForeignKey(
                name: "FK_prompts_websites_WebsiteId",
                table: "prompts");

            migrationBuilder.DropForeignKey(
                name: "FK_social_publications_websites_WebsiteId",
                table: "social_publications");

            migrationBuilder.DropForeignKey(
                name: "FK_tags_websites_WebsiteId",
                table: "tags");

            migrationBuilder.DropTable(
                name: "websites");

            migrationBuilder.DropIndex(
                name: "IX_tags_WebsiteId_Slug",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "IX_tags_WebsiteId_WordPressId",
                table: "tags");

            migrationBuilder.DropIndex(
                name: "IX_social_publications_WebsiteId",
                table: "social_publications");

            migrationBuilder.DropIndex(
                name: "IX_prompts_WebsiteId_Key",
                table: "prompts");

            migrationBuilder.DropIndex(
                name: "IX_prompt_posts_WebsiteId",
                table: "prompt_posts");

            migrationBuilder.DropIndex(
                name: "IX_prompt_inputs_WebsiteId_PromptDate_PromptOrder",
                table: "prompt_inputs");

            migrationBuilder.DropIndex(
                name: "IX_posts_WebsiteId_Slug",
                table: "posts");

            migrationBuilder.DropIndex(
                name: "IX_posts_WebsiteId_WordPressId",
                table: "posts");

            migrationBuilder.DropIndex(
                name: "IX_pages_WebsiteId_Slug",
                table: "pages");

            migrationBuilder.DropIndex(
                name: "IX_pages_WebsiteId_WordPressId",
                table: "pages");

            migrationBuilder.DropIndex(
                name: "IX_media_files_WebsiteId_WordPressId",
                table: "media_files");

            migrationBuilder.DropIndex(
                name: "IX_categories_WebsiteId_Slug",
                table: "categories");

            migrationBuilder.DropIndex(
                name: "IX_categories_WebsiteId_WordPressId",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "tags");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "social_publications");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "prompts");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "prompt_posts");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "prompt_inputs");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "posts");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "pages");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "media_files");

            migrationBuilder.DropColumn(
                name: "WebsiteId",
                table: "categories");

            migrationBuilder.CreateIndex(
                name: "IX_tags_Slug",
                table: "tags",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tags_WordPressId",
                table: "tags",
                column: "WordPressId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_prompts_Key",
                table: "prompts",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_prompt_inputs_PromptDate_PromptOrder",
                table: "prompt_inputs",
                columns: new[] { "PromptDate", "PromptOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_posts_Slug",
                table: "posts",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_posts_WordPressId",
                table: "posts",
                column: "WordPressId",
                unique: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_media_files_WordPressId",
                table: "media_files",
                column: "WordPressId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categories_Slug",
                table: "categories",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_categories_WordPressId",
                table: "categories",
                column: "WordPressId",
                unique: true);
        }
    }
}
