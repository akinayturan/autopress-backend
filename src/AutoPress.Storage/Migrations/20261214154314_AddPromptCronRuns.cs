using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddPromptCronRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "prompt_cron_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WebsiteId = table.Column<long>(type: "bigint", nullable: false),
                    PromptInputId = table.Column<long>(type: "bigint", nullable: false),
                    PromptDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Stage = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AvailableAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LeaseUntil = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LeaseId = table.Column<Guid>(type: "uuid", nullable: true),
                    Error = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EnglishJson = table.Column<string>(type: "text", nullable: true),
                    MetadataJson = table.Column<string>(type: "text", nullable: true),
                    TurkishJson = table.Column<string>(type: "text", nullable: true),
                    PortugueseJson = table.Column<string>(type: "text", nullable: true),
                    Cover = table.Column<byte[]>(type: "bytea", nullable: true),
                    CoverType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    PostId = table.Column<long>(type: "bigint", nullable: true),
                    PostUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_prompt_cron_runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_prompt_cron_runs_prompt_inputs_PromptInputId",
                        column: x => x.PromptInputId,
                        principalTable: "prompt_inputs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_prompt_cron_runs_PromptInputId",
                table: "prompt_cron_runs",
                column: "PromptInputId");

            migrationBuilder.CreateIndex(
                name: "IX_prompt_cron_runs_Status_AvailableAt",
                table: "prompt_cron_runs",
                columns: new[] { "Status", "AvailableAt" });

            migrationBuilder.CreateIndex(
                name: "IX_prompt_cron_runs_WebsiteId",
                table: "prompt_cron_runs",
                column: "WebsiteId",
                unique: true,
                filter: "\"Status\" IN ('Queued', 'Running')");

            migrationBuilder.CreateIndex(
                name: "IX_prompt_cron_runs_WebsiteId_PromptDate",
                table: "prompt_cron_runs",
                columns: new[] { "WebsiteId", "PromptDate" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "prompt_cron_runs");
        }
    }
}
