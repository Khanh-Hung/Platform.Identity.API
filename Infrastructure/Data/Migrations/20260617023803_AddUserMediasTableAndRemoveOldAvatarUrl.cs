using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Platform.Identity.API.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUserMediasTableAndRemoveOldAvatarUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserMedias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    BlobName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContainerName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    AltText = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Url = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true),
                    IsSoftDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserMedias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserMedias_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserMedias_UserId_Type",
                table: "UserMedias",
                columns: new[] { "UserId", "Type" },
                unique: true);

            // Data Migration: Copy existing non-null/non-empty AvatarUrls from Users to UserMedias (Type = 1 is Avatar)
            migrationBuilder.Sql(@"
                INSERT INTO ""UserMedias"" (""Id"", ""UserId"", ""Type"", ""BlobName"", ""ContainerName"", ""FileName"", ""ContentType"", ""Size"", ""AltText"", ""Url"", ""CreatedAt"", ""IsSoftDeleted"")
                SELECT 
                    gen_random_uuid(), 
                    ""Id"", 
                    1, 
                    'migrated_avatar', 
                    'avatars', 
                    'avatar.png', 
                    'image/png', 
                    0, 
                    'Profile Avatar', 
                    ""AvatarUrl"", 
                    NOW(), 
                    FALSE
                FROM ""Users""
                WHERE ""AvatarUrl"" IS NOT NULL AND ""AvatarUrl"" <> '';
            ");

            migrationBuilder.DropColumn(
                name: "AvatarUrl",
                table: "Users");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AvatarUrl",
                table: "Users",
                type: "text",
                nullable: true);

            // Restore AvatarUrl to Users from UserMedias before dropping the table
            migrationBuilder.Sql(@"
                UPDATE ""Users"" u
                SET ""AvatarUrl"" = m.""Url""
                FROM ""UserMedias"" m
                WHERE u.""Id"" = m.""UserId"" AND m.""Type"" = 1;
            ");

            migrationBuilder.DropTable(
                name: "UserMedias");
        }
    }
}
