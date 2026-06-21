using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Identity.API.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOriginalImageAndCropStateToUserMedias : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "CropX",
                table: "UserMedias",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CropY",
                table: "UserMedias",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "CropZoom",
                table: "UserMedias",
                type: "double precision",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalBlobName",
                table: "UserMedias",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OriginalUrl",
                table: "UserMedias",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CropX",
                table: "UserMedias");

            migrationBuilder.DropColumn(
                name: "CropY",
                table: "UserMedias");

            migrationBuilder.DropColumn(
                name: "CropZoom",
                table: "UserMedias");

            migrationBuilder.DropColumn(
                name: "OriginalBlobName",
                table: "UserMedias");

            migrationBuilder.DropColumn(
                name: "OriginalUrl",
                table: "UserMedias");
        }
    }
}
