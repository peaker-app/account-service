using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "moderation_status",
                table: "profiles",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Visible");

            migrationBuilder.AddColumn<bool>(
                name: "moderation_hidden",
                table: "profile_ascents",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "moderation_status",
                table: "profiles");

            migrationBuilder.DropColumn(
                name: "moderation_hidden",
                table: "profile_ascents");
        }
    }
}
