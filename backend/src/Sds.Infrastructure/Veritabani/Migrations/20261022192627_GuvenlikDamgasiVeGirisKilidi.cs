using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class GuvenlikDamgasiVeGirisKilidi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GuvenlikDamgasi",
                table: "kullanicilar",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Mevcut kullanıcılara damga ver; boş damga hiçbir token'la eşleşmez.
            migrationBuilder.Sql("""UPDATE kullanicilar SET "GuvenlikDamgasi" = md5(random()::text || "Id"::text)""");

            migrationBuilder.CreateTable(
                name: "giris_denemeleri",
                columns: table => new
                {
                    Eposta = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    HataliSayisi = table.Column<int>(type: "integer", nullable: false),
                    KilitBitis = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_giris_denemeleri", x => x.Eposta);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "giris_denemeleri");

            migrationBuilder.DropColumn(
                name: "GuvenlikDamgasi",
                table: "kullanicilar");
        }
    }
}
