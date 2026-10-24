using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class NotDuzenleme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NotDuzenlemeOnaylandi",
                table: "sinavlar",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "sinav_ek_not_kalemleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ad = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    Agirlik = table.Column<decimal>(type: "numeric", nullable: true),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    OlusturanId = table.Column<Guid>(type: "uuid", nullable: false),
                    OlusturmaTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_ek_not_kalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_ek_not_kalemleri_kullanicilar_OlusturanId",
                        column: x => x.OlusturanId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinav_ek_not_kalemleri_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_elle_duzeltmeler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Alan = table.Column<int>(type: "integer", nullable: false),
                    EskiPuan = table.Column<decimal>(type: "numeric", nullable: true),
                    YeniPuan = table.Column<decimal>(type: "numeric", nullable: true),
                    HesaplananPuan = table.Column<decimal>(type: "numeric", nullable: true),
                    Aciklama = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_elle_duzeltmeler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_elle_duzeltmeler_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinav_elle_duzeltmeler_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_ek_not_degerleri",
                columns: table => new
                {
                    KalemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OgrenciNo = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Deger = table.Column<decimal>(type: "numeric", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_ek_not_degerleri", x => new { x.KalemId, x.OgrenciNo });
                    table.ForeignKey(
                        name: "FK_sinav_ek_not_degerleri_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinav_ek_not_degerleri_sinav_ek_not_kalemleri_KalemId",
                        column: x => x.KalemId,
                        principalTable: "sinav_ek_not_kalemleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sinav_ek_not_degerleri_KullaniciId",
                table: "sinav_ek_not_degerleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_ek_not_kalemleri_OlusturanId",
                table: "sinav_ek_not_kalemleri",
                column: "OlusturanId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_ek_not_kalemleri_SinavId",
                table: "sinav_ek_not_kalemleri",
                column: "SinavId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_elle_duzeltmeler_KullaniciId",
                table: "sinav_elle_duzeltmeler",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_elle_duzeltmeler_SinavId_Sira",
                table: "sinav_elle_duzeltmeler",
                columns: new[] { "SinavId", "Sira" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sinav_ek_not_degerleri");

            migrationBuilder.DropTable(
                name: "sinav_elle_duzeltmeler");

            migrationBuilder.DropTable(
                name: "sinav_ek_not_kalemleri");

            migrationBuilder.DropColumn(
                name: "NotDuzenlemeOnaylandi",
                table: "sinavlar");
        }
    }
}
