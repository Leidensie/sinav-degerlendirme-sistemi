using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class AcikUcluSinav : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SoruPuanlari",
                table: "sinav_ogrencileri",
                type: "jsonb",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "sinav_puan_kayitlari",
                columns: table => new
                {
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    SoruPuanlari = table.Column<string>(type: "jsonb", nullable: true),
                    SinavNotu = table.Column<decimal>(type: "numeric", nullable: true),
                    Kaynak = table.Column<int>(type: "integer", nullable: false),
                    SatirNo = table.Column<int>(type: "integer", nullable: true),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_puan_kayitlari", x => new { x.SinavId, x.OgrenciNo });
                    table.ForeignKey(
                        name: "FK_sinav_puan_kayitlari_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinav_puan_kayitlari_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sinav_puan_kayitlari_KullaniciId",
                table: "sinav_puan_kayitlari",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sinav_puan_kayitlari");

            migrationBuilder.DropColumn(
                name: "SoruPuanlari",
                table: "sinav_ogrencileri");
        }
    }
}
