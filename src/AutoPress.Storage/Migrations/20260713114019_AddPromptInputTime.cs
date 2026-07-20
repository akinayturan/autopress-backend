using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddPromptInputTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "PromptTime",
                table: "prompt_inputs",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.Sql("""
                update prompt_inputs
                set "PromptTime" = ("ScheduledAt" at time zone 'Europe/Istanbul')::time
                where "PromptTime" is null
                  and "ScheduledAt" is not null;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PromptTime",
                table: "prompt_inputs");
        }
    }
}
