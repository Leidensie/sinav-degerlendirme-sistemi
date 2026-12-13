using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class BolognaAktarimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Sira",
                table: "ogrenme_ciktilari",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Surum",
                table: "ogrenme_ciktilari",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "Akts",
                table: "dersler",
                type: "numeric(4,1)",
                precision: 4,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Kredi",
                table: "dersler",
                type: "numeric(4,1)",
                precision: 4,
                scale: 1,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Sira",
                table: "ogrenme_ciktilari");

            migrationBuilder.DropColumn(
                name: "Surum",
                table: "ogrenme_ciktilari");

            migrationBuilder.DropColumn(
                name: "Akts",
                table: "dersler");

            migrationBuilder.DropColumn(
                name: "Kredi",
                table: "dersler");
        }
    }
}
