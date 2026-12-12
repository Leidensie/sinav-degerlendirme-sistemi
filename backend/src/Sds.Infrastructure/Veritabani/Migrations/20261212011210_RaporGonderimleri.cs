using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class RaporGonderimleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rapor_gonderimleri",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DersId = table.Column<Guid>(type: "uuid", nullable: false),
                    BolumId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tur = table.Column<int>(type: "integer", nullable: false),
                    SinavTuru = table.Column<int>(type: "integer", nullable: true),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    GonderimTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    GonderenId = table.Column<Guid>(type: "uuid", nullable: true),
                    RevizyonAciklamasi = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rapor_gonderimleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_rapor_gonderimleri_bolumler_BolumId",
                        column: x => x.BolumId,
                        principalTable: "bolumler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_rapor_gonderimleri_dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "rapor_durum_gecmisi",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RaporId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: true),
                    KullaniciAdi = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Durum = table.Column<int>(type: "integer", nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rapor_durum_gecmisi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_rapor_durum_gecmisi_rapor_gonderimleri_RaporId",
                        column: x => x.RaporId,
                        principalTable: "rapor_gonderimleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_rapor_durum_gecmisi_RaporId",
                table: "rapor_durum_gecmisi",
                column: "RaporId");

            migrationBuilder.CreateIndex(
                name: "IX_rapor_gonderimleri_BolumId_Durum",
                table: "rapor_gonderimleri",
                columns: new[] { "BolumId", "Durum" });

            migrationBuilder.CreateIndex(
                name: "IX_rapor_gonderimleri_DersId_Tur_SinavTuru",
                table: "rapor_gonderimleri",
                columns: new[] { "DersId", "Tur", "SinavTuru" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rapor_durum_gecmisi");

            migrationBuilder.DropTable(
                name: "rapor_gonderimleri");
        }
    }
}
