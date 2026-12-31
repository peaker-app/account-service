using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TrackOutOfOrderAscentEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_event_at_utc",
                table: "profile_ascents",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            migrationBuilder.CreateTable(
                name: "unprojected_ascents",
                columns: table => new
                {
                    ascent_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    is_deleted = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    ascent_date = table.Column<DateTime>(type: "date", nullable: true),
                    visibility = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    moderation_hidden = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    last_event_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_unprojected_ascents", x => x.ascent_id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "unprojected_ascents");

            migrationBuilder.DropColumn(
                name: "last_event_at_utc",
                table: "profile_ascents");
        }
    }
}
