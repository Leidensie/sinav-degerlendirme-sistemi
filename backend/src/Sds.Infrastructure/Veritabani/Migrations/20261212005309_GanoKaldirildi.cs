using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class GanoKaldirildi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ogrenci_ganolari");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ogrenci_ganolari",
                columns: table => new
                {
                    DegerlendirmeId = table.Column<Guid>(type: "uuid", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Gano = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ogrenci_ganolari", x => new { x.DegerlendirmeId, x.OgrenciNo });
                    table.ForeignKey(
                        name: "FK_ogrenci_ganolari_donem_degerlendirmeleri_DegerlendirmeId",
                        column: x => x.DegerlendirmeId,
                        principalTable: "donem_degerlendirmeleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ogrenci_ganolari_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ogrenci_ganolari_KullaniciId",
                table: "ogrenci_ganolari",
                column: "KullaniciId");
        }
    }
}
