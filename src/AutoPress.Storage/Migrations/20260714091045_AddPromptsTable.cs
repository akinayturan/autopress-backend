using System;
using System.IO;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddPromptsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PromptId",
                table: "prompt_inputs",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "prompts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Content = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prompts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_prompt_inputs_PromptId",
                table: "prompt_inputs",
                column: "PromptId");

            migrationBuilder.CreateIndex(
                name: "IX_prompts_Key",
                table: "prompts",
                column: "Key",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_prompt_inputs_prompts_PromptId",
                table: "prompt_inputs",
                column: "PromptId",
                principalTable: "prompts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            var defaultPromptContent = EscapeSql(LoadDefaultPromptContent());
            migrationBuilder.Sql($"""
                insert into prompts ("Name", "Key", "Description", "Content", "IsActive", "CreatedAt")
                values (
                    'Article Prompt',
                    'article-default',
                    'Default eskipano.com article generation prompt.',
                    '{defaultPromptContent}',
                    true,
                    now()
                )
                on conflict ("Key") do update set
                    "Name" = excluded."Name",
                    "Description" = excluded."Description",
                    "Content" = excluded."Content",
                    "IsActive" = excluded."IsActive",
                    "UpdatedAt" = now();

                update prompt_inputs
                set "PromptId" = (select "Id" from prompts where "Key" = 'article-default')
                where "PromptId" is null
                  and ("TemplateFilePath" is null or "TemplateFilePath" = 'files/other/prompt.txt');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_prompt_inputs_prompts_PromptId",
                table: "prompt_inputs");

            migrationBuilder.DropTable(
                name: "prompts");

            migrationBuilder.DropIndex(
                name: "IX_prompt_inputs_PromptId",
                table: "prompt_inputs");

            migrationBuilder.DropColumn(
                name: "PromptId",
                table: "prompt_inputs");
        }

        private static string LoadDefaultPromptContent()
        {
            var candidates = new[]
            {
                Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "../../../files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../files/other/prompt.txt")),
                Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../../files/other/prompt.txt"))
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return File.ReadAllText(candidate);
                }
            }

            return """
                eskipano.com için **{KATEGORİ}** kategorisine uygun,
                **{MAKALE KONUSU}** başlıklı **3 dilli (TR, EN, PT-BR)** kapsamlı bir nostalji makalesi üret.
                """;
        }

        private static string EscapeSql(string value)
            => value.Replace("'", "''");
    }
}
