using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddLanguages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "languages",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    LanguageName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    LanguageCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    IconId = table.Column<long>(type: "bigint", nullable: true),
                    ParentId = table.Column<long>(type: "bigint", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_languages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_languages_languages_ParentId",
                        column: x => x.ParentId,
                        principalTable: "languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_languages_media_files_IconId",
                        column: x => x.IconId,
                        principalTable: "media_files",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "language_values",
                columns: table => new
                {
                    LanguageId = table.Column<long>(type: "bigint", nullable: false),
                    Key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_language_values", x => new { x.LanguageId, x.Key });
                    table.ForeignKey(
                        name: "FK_language_values_languages_LanguageId",
                        column: x => x.LanguageId,
                        principalTable: "languages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_languages_IconId",
                table: "languages",
                column: "IconId");

            migrationBuilder.CreateIndex(
                name: "IX_languages_LanguageCode",
                table: "languages",
                column: "LanguageCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_languages_ParentId",
                table: "languages",
                column: "ParentId");

            migrationBuilder.InsertData(
                table: "languages",
                columns: new[] { "Id", "Enabled", "Priority", "Name", "LanguageName", "LanguageCode", "CreatedAt" },
                values: new object[,]
                {
                    { 1L, true, 1, "English", "English", "en", DateTimeOffset.UnixEpoch },
                    { 2L, true, 2, "Türkçe", "Turkish", "tr", DateTimeOffset.UnixEpoch },
                    { 3L, true, 3, "Português", "Portuguese", "pt", DateTimeOffset.UnixEpoch }
                });

            migrationBuilder.Sql(
                "SELECT setval(pg_get_serial_sequence('languages', 'Id'), (SELECT MAX(\"Id\") FROM languages));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "language_values");

            migrationBuilder.DropTable(
                name: "languages");
        }
    }
}
