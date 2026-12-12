using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class YapayZekaAlanlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Degerlendirme",
                table: "sinavlar",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "KitapcikMetinleri",
                table: "sinavlar",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<string>(
                name: "SikEslemeleri",
                table: "sinav_kitapcik_eslemeleri",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Degerlendirme",
                table: "sinavlar");

            migrationBuilder.DropColumn(
                name: "KitapcikMetinleri",
                table: "sinavlar");

            migrationBuilder.DropColumn(
                name: "SikEslemeleri",
                table: "sinav_kitapcik_eslemeleri");
        }
    }
}
