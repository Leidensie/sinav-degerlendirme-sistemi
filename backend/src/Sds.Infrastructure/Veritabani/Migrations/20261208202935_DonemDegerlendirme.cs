using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class DonemDegerlendirme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HarfSemasi",
                table: "sinavlar",
                type: "jsonb",
                nullable: true);

            // Aşama 8'den önce tamamlanmış sınavlara o zamanki (varsayılan) harf notu şeması snapshot olarak yazılır.
            migrationBuilder.Sql(
                """
                UPDATE sinavlar SET "HarfSemasi" = '{"ad":"Varsayılan","surum":1,"araliklar":[{"harf":"AA","altSinir":90},{"harf":"BA","altSinir":85},{"harf":"BB","altSinir":80},{"harf":"CB","altSinir":70},{"harf":"CC","altSinir":60},{"harf":"DC","altSinir":50},{"harf":"FF","altSinir":0}]}'::jsonb
                WHERE "Durum" = 2 AND "HarfSemasi" IS NULL; -- SinavDurumu.Tamamlandi
                """);

            migrationBuilder.CreateTable(
                name: "donem_degerlendirmeleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DersId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kurallar = table.Column<string>(type: "jsonb", nullable: false),
                    KuralTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KuralKopyalayanId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_donem_degerlendirmeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_donem_degerlendirmeleri_dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_donem_degerlendirmeleri_kullanicilar_KuralKopyalayanId",
                        column: x => x.KuralKopyalayanId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "IX_donem_degerlendirmeleri_DersId",
                table: "donem_degerlendirmeleri",
                column: "DersId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_donem_degerlendirmeleri_KuralKopyalayanId",
                table: "donem_degerlendirmeleri",
                column: "KuralKopyalayanId");

            migrationBuilder.CreateIndex(
                name: "IX_ogrenci_ganolari_KullaniciId",
                table: "ogrenci_ganolari",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ogrenci_ganolari");

            migrationBuilder.DropTable(
                name: "donem_degerlendirmeleri");

            migrationBuilder.DropColumn(
                name: "HarfSemasi",
                table: "sinavlar");
        }
    }
}
