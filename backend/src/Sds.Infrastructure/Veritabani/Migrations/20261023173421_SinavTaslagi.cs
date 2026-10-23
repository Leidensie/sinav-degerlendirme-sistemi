using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class SinavTaslagi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sinavlar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DersId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    Format = table.Column<int>(type: "integer", nullable: false),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    OlusturanId = table.Column<Guid>(type: "uuid", nullable: false),
                    OlusturmaTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    GuncellemeTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OptikFormati = table.Column<string>(type: "jsonb", nullable: true),
                    OnerilenSoruSayisi = table.Column<int>(type: "integer", nullable: true),
                    MaksPuan = table.Column<decimal>(type: "numeric", nullable: false),
                    SoruSayisi = table.Column<int>(type: "integer", nullable: true),
                    KitapcikSayisi = table.Column<int>(type: "integer", nullable: false),
                    DinamikPuan = table.Column<bool>(type: "boolean", nullable: false),
                    CokluDogru = table.Column<bool>(type: "boolean", nullable: false),
                    AnahtarOnaylandi = table.Column<bool>(type: "boolean", nullable: false),
                    EslestirmeBaslatildi = table.Column<bool>(type: "boolean", nullable: false),
                    EslestirmeOnaylandi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinavlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinavlar_dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinavlar_kullanicilar_OlusturanId",
                        column: x => x.OlusturanId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sistem_ayarlari",
                columns: table => new
                {
                    Anahtar = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    DegerJson = table.Column<string>(type: "jsonb", nullable: false),
                    GuncellemeTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sistem_ayarlari", x => x.Anahtar);
                });

            migrationBuilder.CreateTable(
                name: "sinav_cevap_anahtarlari",
                columns: table => new
                {
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kitapcik = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    KaynakSatirNo = table.Column<int>(type: "integer", nullable: true),
                    Sorular = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_cevap_anahtarlari", x => new { x.SinavId, x.Kitapcik });
                    table.ForeignKey(
                        name: "FK_sinav_cevap_anahtarlari_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_dosyalari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    DosyaAdi = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    Boyut = table.Column<long>(type: "bigint", nullable: false),
                    YukleyenId = table.Column<Guid>(type: "uuid", nullable: false),
                    YuklemeTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Kodlama = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Hatalar = table.Column<string>(type: "jsonb", nullable: false),
                    Uyarilar = table.Column<string>(type: "jsonb", nullable: false),
                    HataliSatirlar = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_dosyalari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_dosyalari_kullanicilar_YukleyenId",
                        column: x => x.YukleyenId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinav_dosyalari_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_liste_ogrencileri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    DosyaSira = table.Column<int>(type: "integer", nullable: false),
                    SatirNo = table.Column<int>(type: "integer", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    GozArdi = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_liste_ogrencileri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_liste_ogrencileri_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_ogrencileri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    OptikSatirNo = table.Column<int>(type: "integer", nullable: true),
                    Kitapcik = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: true),
                    Cevaplar = table.Column<string>(type: "text", nullable: true),
                    EslesmeKaynagi = table.Column<int>(type: "integer", nullable: true),
                    HamPuan = table.Column<decimal>(type: "numeric", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_ogrencileri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_ogrencileri_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_optik_kayitlari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    SatirNo = table.Column<int>(type: "integer", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    NumaraBos = table.Column<bool>(type: "boolean", nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Kitapcik = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    SinavTuruKodu = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Cevaplar = table.Column<string>(type: "text", nullable: false),
                    EslesenListeOgrenciId = table.Column<Guid>(type: "uuid", nullable: true),
                    EslesmeKaynagi = table.Column<int>(type: "integer", nullable: true),
                    GozArdi = table.Column<bool>(type: "boolean", nullable: false),
                    SeciliKitapcik = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_optik_kayitlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_optik_kayitlari_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_dosya_icerikleri",
                columns: table => new
                {
                    DosyaId = table.Column<Guid>(type: "uuid", nullable: false),
                    Icerik = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_dosya_icerikleri", x => x.DosyaId);
                    table.ForeignKey(
                        name: "FK_sinav_dosya_icerikleri_sinav_dosyalari_DosyaId",
                        column: x => x.DosyaId,
                        principalTable: "sinav_dosyalari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sinav_dosyalari_SinavId_Tur_Sira",
                table: "sinav_dosyalari",
                columns: new[] { "SinavId", "Tur", "Sira" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sinav_dosyalari_YukleyenId",
                table: "sinav_dosyalari",
                column: "YukleyenId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_liste_ogrencileri_SinavId",
                table: "sinav_liste_ogrencileri",
                column: "SinavId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_ogrencileri_SinavId",
                table: "sinav_ogrencileri",
                column: "SinavId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_optik_kayitlari_SinavId_SatirNo",
                table: "sinav_optik_kayitlari",
                columns: new[] { "SinavId", "SatirNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sinavlar_DersId_Tur",
                table: "sinavlar",
                columns: new[] { "DersId", "Tur" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sinavlar_OlusturanId",
                table: "sinavlar",
                column: "OlusturanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sinav_cevap_anahtarlari");

            migrationBuilder.DropTable(
                name: "sinav_dosya_icerikleri");

            migrationBuilder.DropTable(
                name: "sinav_liste_ogrencileri");

            migrationBuilder.DropTable(
                name: "sinav_ogrencileri");

            migrationBuilder.DropTable(
                name: "sinav_optik_kayitlari");

            migrationBuilder.DropTable(
                name: "sistem_ayarlari");

            migrationBuilder.DropTable(
                name: "sinav_dosyalari");

            migrationBuilder.DropTable(
                name: "sinavlar");
        }
    }
}
