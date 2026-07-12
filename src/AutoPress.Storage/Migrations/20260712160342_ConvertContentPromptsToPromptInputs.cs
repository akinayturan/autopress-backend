using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class ConvertContentPromptsToPromptInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_content_prompts_categories_CategoryId",
                table: "content_prompts");

            migrationBuilder.DropForeignKey(
                name: "FK_content_prompts_media_files_MediaFileId",
                table: "content_prompts");

            migrationBuilder.DropForeignKey(
                name: "FK_prompt_posts_content_prompts_ContentPromptId",
                table: "prompt_posts");

            migrationBuilder.DropForeignKey(
                name: "FK_social_publications_content_prompts_ContentPromptId",
                table: "social_publications");

            migrationBuilder.DropPrimaryKey(
                name: "PK_content_prompts",
                table: "content_prompts");

            migrationBuilder.DropIndex(
                name: "IX_content_prompts_PromptFilePath",
                table: "content_prompts");

            migrationBuilder.DropColumn(
                name: "ArticleText",
                table: "content_prompts");

            migrationBuilder.DropColumn(
                name: "PromptFilePath",
                table: "content_prompts");

            migrationBuilder.DropColumn(
                name: "PromptText",
                table: "content_prompts");

            migrationBuilder.RenameTable(
                name: "content_prompts",
                newName: "prompt_inputs");

            migrationBuilder.RenameColumn(
                name: "ContentPromptId",
                table: "social_publications",
                newName: "PromptInputId");

            migrationBuilder.RenameIndex(
                name: "IX_social_publications_ContentPromptId_Platform",
                table: "social_publications",
                newName: "IX_social_publications_PromptInputId_Platform");

            migrationBuilder.RenameColumn(
                name: "ContentPromptId",
                table: "prompt_posts",
                newName: "PromptInputId");

            migrationBuilder.RenameIndex(
                name: "IX_prompt_posts_ContentPromptId",
                table: "prompt_posts",
                newName: "IX_prompt_posts_PromptInputId");

            migrationBuilder.RenameIndex(
                name: "IX_content_prompts_PromptDate_PromptOrder",
                table: "prompt_inputs",
                newName: "IX_prompt_inputs_PromptDate_PromptOrder");

            migrationBuilder.RenameIndex(
                name: "IX_content_prompts_MediaFileId",
                table: "prompt_inputs",
                newName: "IX_prompt_inputs_MediaFileId");

            migrationBuilder.RenameIndex(
                name: "IX_content_prompts_CategoryId",
                table: "prompt_inputs",
                newName: "IX_prompt_inputs_CategoryId");

            migrationBuilder.AddColumn<string>(
                name: "TemplateFilePath",
                table: "prompt_inputs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "files/other/prompt.txt");

            migrationBuilder.AddPrimaryKey(
                name: "PK_prompt_inputs",
                table: "prompt_inputs",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_inputs_categories_CategoryId",
                table: "prompt_inputs",
                column: "CategoryId",
                principalTable: "categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_inputs_media_files_MediaFileId",
                table: "prompt_inputs",
                column: "MediaFileId",
                principalTable: "media_files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_posts_prompt_inputs_PromptInputId",
                table: "prompt_posts",
                column: "PromptInputId",
                principalTable: "prompt_inputs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_social_publications_prompt_inputs_PromptInputId",
                table: "social_publications",
                column: "PromptInputId",
                principalTable: "prompt_inputs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_prompt_inputs_categories_CategoryId",
                table: "prompt_inputs");

            migrationBuilder.DropForeignKey(
                name: "FK_prompt_inputs_media_files_MediaFileId",
                table: "prompt_inputs");

            migrationBuilder.DropForeignKey(
                name: "FK_prompt_posts_prompt_inputs_PromptInputId",
                table: "prompt_posts");

            migrationBuilder.DropForeignKey(
                name: "FK_social_publications_prompt_inputs_PromptInputId",
                table: "social_publications");

            migrationBuilder.DropPrimaryKey(
                name: "PK_prompt_inputs",
                table: "prompt_inputs");

            migrationBuilder.DropColumn(
                name: "TemplateFilePath",
                table: "prompt_inputs");

            migrationBuilder.AddColumn<string>(
                name: "ArticleText",
                table: "prompt_inputs",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PromptFilePath",
                table: "prompt_inputs",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PromptText",
                table: "prompt_inputs",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                update prompt_inputs
                set "PromptFilePath" = 'files/' || to_char("PromptDate", 'YYYY-MM-DD') || '/prompt-' || "PromptOrder" || '.txt'
                where "PromptFilePath" = '';
                """);

            migrationBuilder.RenameTable(
                name: "prompt_inputs",
                newName: "content_prompts");

            migrationBuilder.RenameColumn(
                name: "PromptInputId",
                table: "social_publications",
                newName: "ContentPromptId");

            migrationBuilder.RenameIndex(
                name: "IX_social_publications_PromptInputId_Platform",
                table: "social_publications",
                newName: "IX_social_publications_ContentPromptId_Platform");

            migrationBuilder.RenameColumn(
                name: "PromptInputId",
                table: "prompt_posts",
                newName: "ContentPromptId");

            migrationBuilder.RenameIndex(
                name: "IX_prompt_posts_PromptInputId",
                table: "prompt_posts",
                newName: "IX_prompt_posts_ContentPromptId");

            migrationBuilder.RenameIndex(
                name: "IX_prompt_inputs_PromptDate_PromptOrder",
                table: "content_prompts",
                newName: "IX_content_prompts_PromptDate_PromptOrder");

            migrationBuilder.RenameIndex(
                name: "IX_prompt_inputs_MediaFileId",
                table: "content_prompts",
                newName: "IX_content_prompts_MediaFileId");

            migrationBuilder.RenameIndex(
                name: "IX_prompt_inputs_CategoryId",
                table: "content_prompts",
                newName: "IX_content_prompts_CategoryId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_content_prompts",
                table: "content_prompts",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_content_prompts_PromptFilePath",
                table: "content_prompts",
                column: "PromptFilePath",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_content_prompts_categories_CategoryId",
                table: "content_prompts",
                column: "CategoryId",
                principalTable: "categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_content_prompts_media_files_MediaFileId",
                table: "content_prompts",
                column: "MediaFileId",
                principalTable: "media_files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_posts_content_prompts_ContentPromptId",
                table: "prompt_posts",
                column: "ContentPromptId",
                principalTable: "content_prompts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_social_publications_content_prompts_ContentPromptId",
                table: "social_publications",
                column: "ContentPromptId",
                principalTable: "content_prompts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
