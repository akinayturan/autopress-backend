using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddContentPromptArchive : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "content_prompts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PromptDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PromptOrder = table.Column<int>(type: "integer", nullable: false),
                    CategoryId = table.Column<long>(type: "bigint", nullable: true),
                    TopicTitle = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    PromptText = table.Column<string>(type: "text", nullable: false),
                    ArticleText = table.Column<string>(type: "text", nullable: true),
                    PromptFilePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ArticleFilePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ImageFilePath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    MediaFileId = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ScheduledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_content_prompts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_content_prompts_categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_content_prompts_media_files_MediaFileId",
                        column: x => x.MediaFileId,
                        principalTable: "media_files",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "prompt_posts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContentPromptId = table.Column<long>(type: "bigint", nullable: false),
                    PostId = table.Column<long>(type: "bigint", nullable: true),
                    WordPressPostId = table.Column<long>(type: "bigint", nullable: true),
                    Slug = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    PostUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublishResult = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prompt_posts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_prompt_posts_content_prompts_ContentPromptId",
                        column: x => x.ContentPromptId,
                        principalTable: "content_prompts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_prompt_posts_posts_PostId",
                        column: x => x.PostId,
                        principalTable: "posts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "social_publications",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContentPromptId = table.Column<long>(type: "bigint", nullable: false),
                    Platform = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    AltText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Hashtags = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    BoardId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    BoardSectionId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ExternalId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    ExternalUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SocialLink = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PublishResult = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_social_publications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_social_publications_content_prompts_ContentPromptId",
                        column: x => x.ContentPromptId,
                        principalTable: "content_prompts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_content_prompts_CategoryId",
                table: "content_prompts",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_content_prompts_MediaFileId",
                table: "content_prompts",
                column: "MediaFileId");

            migrationBuilder.CreateIndex(
                name: "IX_content_prompts_PromptDate_PromptOrder",
                table: "content_prompts",
                columns: new[] { "PromptDate", "PromptOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_content_prompts_PromptFilePath",
                table: "content_prompts",
                column: "PromptFilePath",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_prompt_posts_ContentPromptId",
                table: "prompt_posts",
                column: "ContentPromptId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_prompt_posts_PostId",
                table: "prompt_posts",
                column: "PostId");

            migrationBuilder.CreateIndex(
                name: "IX_social_publications_ContentPromptId_Platform",
                table: "social_publications",
                columns: new[] { "ContentPromptId", "Platform" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "prompt_posts");

            migrationBuilder.DropTable(
                name: "social_publications");

            migrationBuilder.DropTable(
                name: "content_prompts");
        }
    }
}
