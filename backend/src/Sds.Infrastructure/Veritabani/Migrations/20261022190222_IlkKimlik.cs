using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class IlkKimlik : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "kullanicilar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AdSoyad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Eposta = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PersonelNo = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Unvan = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SifreHash = table.Column<string>(type: "text", nullable: false),
                    Roller = table.Column<int>(type: "integer", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "boolean", nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kullanicilar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sifre_sifirlama_talepleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    IsleyenId = table.Column<Guid>(type: "uuid", nullable: true),
                    IslemTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sifre_sifirlama_talepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sifre_sifirlama_talepleri_kullanicilar_IsleyenId",
                        column: x => x.IsleyenId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_sifre_sifirlama_talepleri_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_kullanicilar_Eposta",
                table: "kullanicilar",
                column: "Eposta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sifre_sifirlama_talepleri_Durum_Tarih",
                table: "sifre_sifirlama_talepleri",
                columns: new[] { "Durum", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_sifre_sifirlama_talepleri_IsleyenId",
                table: "sifre_sifirlama_talepleri",
                column: "IsleyenId");

            migrationBuilder.CreateIndex(
                name: "IX_sifre_sifirlama_talepleri_KullaniciId",
                table: "sifre_sifirlama_talepleri",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sifre_sifirlama_talepleri");

            migrationBuilder.DropTable(
                name: "kullanicilar");
        }
    }
}
