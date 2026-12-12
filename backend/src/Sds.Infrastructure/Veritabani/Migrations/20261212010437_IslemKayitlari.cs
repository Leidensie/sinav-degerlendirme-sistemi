using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class IslemKayitlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "islem_kayitlari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: true),
                    KullaniciAdi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Rol = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    BolumId = table.Column<Guid>(type: "uuid", nullable: true),
                    DersId = table.Column<Guid>(type: "uuid", nullable: true),
                    DersEtiketi = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Sinav = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Ayrinti = table.Column<string>(type: "character varying(8000)", maxLength: 8000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_islem_kayitlari", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_islem_kayitlari_BolumId_Tarih",
                table: "islem_kayitlari",
                columns: new[] { "BolumId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_islem_kayitlari_DersId",
                table: "islem_kayitlari",
                column: "DersId");

            migrationBuilder.CreateIndex(
                name: "IX_islem_kayitlari_KullaniciId_Tarih",
                table: "islem_kayitlari",
                columns: new[] { "KullaniciId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_islem_kayitlari_Tarih",
                table: "islem_kayitlari",
                column: "Tarih");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "islem_kayitlari");
        }
    }
}
