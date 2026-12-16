using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AutoPress.Storage.Migrations;

/// <inheritdoc />
public partial class _20261216131627_AddImportedComments : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "comments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                WebsiteId = table.Column<long>(type: "bigint", nullable: false),
                PostId = table.Column<long>(type: "bigint", nullable: false),
                WordPressId = table.Column<long>(type: "bigint", nullable: true),
                ParentCommentId = table.Column<long>(type: "bigint", nullable: true),
                AuthorName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                Content = table.Column<string>(type: "text", nullable: false),
                Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                WordPressStatus = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                CommentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_comments", x => x.Id);
                table.ForeignKey(
                    name: "FK_comments_comments_ParentCommentId",
                    column: x => x.ParentCommentId,
                    principalTable: "comments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_comments_posts_PostId",
                    column: x => x.PostId,
                    principalTable: "posts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_comments_websites_WebsiteId",
                    column: x => x.WebsiteId,
                    principalTable: "websites",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_comments_ParentCommentId",
            table: "comments",
            column: "ParentCommentId");

        migrationBuilder.CreateIndex(
            name: "IX_comments_PostId_Status",
            table: "comments",
            columns: new[] { "PostId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_comments_WebsiteId_WordPressId",
            table: "comments",
            columns: new[] { "WebsiteId", "WordPressId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "comments");
    }
}
