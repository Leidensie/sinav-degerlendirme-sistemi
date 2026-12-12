using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class RollerVeBolumler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BolumId",
                table: "kullanicilar",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BolumId",
                table: "dersler",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "Durum",
                table: "akademik_donemler",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ders_yardimcilari",
                columns: table => new
                {
                    DersId = table.Column<Guid>(type: "uuid", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    AtayanId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ders_yardimcilari", x => new { x.DersId, x.KullaniciId });
                    table.ForeignKey(
                        name: "FK_ders_yardimcilari_dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ders_yardimcilari_kullanicilar_AtayanId",
                        column: x => x.AtayanId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ders_yardimcilari_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "fakulteler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fakulteler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "bolumler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FakulteId = table.Column<Guid>(type: "uuid", nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bolumler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_bolumler_fakulteler_FakulteId",
                        column: x => x.FakulteId,
                        principalTable: "fakulteler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_kullanicilar_BolumId",
                table: "kullanicilar",
                column: "BolumId");

            migrationBuilder.CreateIndex(
                name: "IX_dersler_BolumId",
                table: "dersler",
                column: "BolumId");

            migrationBuilder.CreateIndex(
                name: "IX_bolumler_FakulteId",
                table: "bolumler",
                column: "FakulteId");

            migrationBuilder.CreateIndex(
                name: "IX_ders_yardimcilari_AtayanId",
                table: "ders_yardimcilari",
                column: "AtayanId");

            migrationBuilder.CreateIndex(
                name: "IX_ders_yardimcilari_KullaniciId",
                table: "ders_yardimcilari",
                column: "KullaniciId");

            // v2 öncesi veriyi taşı (GEREKSINIMLER-v2 §1): başlangıç fakültesi ve bölümü (VarsayilanKurum), tüm dersler bu bölüme,
            // öğretim üyeleri (rol bayrağı 2 = Öğretim Elemanı) bu bölüme bağlanır. Eski Admin (1) aynı değerle Dekanlık olur.
            migrationBuilder.Sql("""
                INSERT INTO fakulteler ("Id", "Ad") VALUES ('5d5a0f0e-1a2b-4c3d-8e9f-000000000001', 'Teknoloji Fakültesi');
                INSERT INTO bolumler ("Id", "FakulteId", "Ad") VALUES ('5d5a0f0e-1a2b-4c3d-8e9f-000000000101', '5d5a0f0e-1a2b-4c3d-8e9f-000000000001', 'Bilgisayar Mühendisliği');
                UPDATE dersler SET "BolumId" = '5d5a0f0e-1a2b-4c3d-8e9f-000000000101';
                UPDATE kullanicilar SET "BolumId" = '5d5a0f0e-1a2b-4c3d-8e9f-000000000101' WHERE ("Roller" & 2) <> 0;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_dersler_bolumler_BolumId",
                table: "dersler",
                column: "BolumId",
                principalTable: "bolumler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_kullanicilar_bolumler_BolumId",
                table: "kullanicilar",
                column: "BolumId",
                principalTable: "bolumler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_dersler_bolumler_BolumId",
                table: "dersler");

            migrationBuilder.DropForeignKey(
                name: "FK_kullanicilar_bolumler_BolumId",
                table: "kullanicilar");

            migrationBuilder.DropTable(
                name: "bolumler");

            migrationBuilder.DropTable(
                name: "ders_yardimcilari");

            migrationBuilder.DropTable(
                name: "fakulteler");

            migrationBuilder.DropIndex(
                name: "IX_kullanicilar_BolumId",
                table: "kullanicilar");

            migrationBuilder.DropIndex(
                name: "IX_dersler_BolumId",
                table: "dersler");

            migrationBuilder.DropColumn(
                name: "BolumId",
                table: "kullanicilar");

            migrationBuilder.DropColumn(
                name: "BolumId",
                table: "dersler");

            migrationBuilder.DropColumn(
                name: "Durum",
                table: "akademik_donemler");
        }
    }
}
