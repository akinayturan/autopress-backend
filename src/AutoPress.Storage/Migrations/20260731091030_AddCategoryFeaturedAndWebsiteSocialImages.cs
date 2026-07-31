using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryFeaturedAndWebsiteSocialImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "DefaultSocialImageMediaFileId",
                table: "websites",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FeaturedImageId",
                table: "categories",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_websites_DefaultSocialImageMediaFileId",
                table: "websites",
                column: "DefaultSocialImageMediaFileId");

            migrationBuilder.CreateIndex(
                name: "IX_categories_FeaturedImageId",
                table: "categories",
                column: "FeaturedImageId");

            migrationBuilder.AddForeignKey(
                name: "FK_categories_media_files_FeaturedImageId",
                table: "categories",
                column: "FeaturedImageId",
                principalTable: "media_files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_websites_media_files_DefaultSocialImageMediaFileId",
                table: "websites",
                column: "DefaultSocialImageMediaFileId",
                principalTable: "media_files",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_categories_media_files_FeaturedImageId",
                table: "categories");

            migrationBuilder.DropForeignKey(
                name: "FK_websites_media_files_DefaultSocialImageMediaFileId",
                table: "websites");

            migrationBuilder.DropIndex(
                name: "IX_websites_DefaultSocialImageMediaFileId",
                table: "websites");

            migrationBuilder.DropIndex(
                name: "IX_categories_FeaturedImageId",
                table: "categories");

            migrationBuilder.DropColumn(
                name: "DefaultSocialImageMediaFileId",
                table: "websites");

            migrationBuilder.DropColumn(
                name: "FeaturedImageId",
                table: "categories");
        }
    }
}
