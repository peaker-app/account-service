using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileSearchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE profiles MODIFY display_name VARCHAR(60) "
                + "CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci NOT NULL;");

            migrationBuilder.CreateIndex(
                name: "ix_profiles_display_name",
                table: "profiles",
                column: "display_name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_profiles_display_name",
                table: "profiles");
        }
    }
}
