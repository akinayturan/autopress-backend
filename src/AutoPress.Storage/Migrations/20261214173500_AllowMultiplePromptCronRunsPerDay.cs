using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AllowMultiplePromptCronRunsPerDay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_prompt_cron_runs_WebsiteId_PromptDate",
                table: "prompt_cron_runs");

            migrationBuilder.CreateIndex(
                name: "IX_prompt_cron_runs_WebsiteId_PromptInputId",
                table: "prompt_cron_runs",
                columns: new[] { "WebsiteId", "PromptInputId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_prompt_cron_runs_WebsiteId_PromptInputId",
                table: "prompt_cron_runs");

            migrationBuilder.CreateIndex(
                name: "IX_prompt_cron_runs_WebsiteId_PromptDate",
                table: "prompt_cron_runs",
                columns: new[] { "WebsiteId", "PromptDate" },
                unique: true);
        }
    }
}
