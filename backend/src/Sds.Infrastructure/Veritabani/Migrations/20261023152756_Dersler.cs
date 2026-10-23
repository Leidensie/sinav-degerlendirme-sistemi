using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class Dersler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "akademik_donemler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Yil = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: false),
                    Donem = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_akademik_donemler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "dersler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    AkademikDonemId = table.Column<Guid>(type: "uuid", nullable: false),
                    OgretimTuru = table.Column<int>(type: "integer", nullable: true),
                    Sinif = table.Column<int>(type: "integer", nullable: true),
                    OlusturanId = table.Column<Guid>(type: "uuid", nullable: false),
                    OlusturmaTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dersler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_dersler_akademik_donemler_AkademikDonemId",
                        column: x => x.AkademikDonemId,
                        principalTable: "akademik_donemler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dersler_kullanicilar_OlusturanId",
                        column: x => x.OlusturanId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ders_egitmenleri",
                columns: table => new
                {
                    DersId = table.Column<Guid>(type: "uuid", nullable: false),
                    KullaniciId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ders_egitmenleri", x => new { x.DersId, x.KullaniciId });
                    table.ForeignKey(
                        name: "FK_ders_egitmenleri_dersler_DersId",
                        column: x => x.DersId,
                        principalTable: "dersler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ders_egitmenleri_kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_akademik_donemler_Yil_Donem",
                table: "akademik_donemler",
                columns: new[] { "Yil", "Donem" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ders_egitmenleri_KullaniciId",
                table: "ders_egitmenleri",
                column: "KullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_dersler_AkademikDonemId_Kod",
                table: "dersler",
                columns: new[] { "AkademikDonemId", "Kod" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dersler_OlusturanId",
                table: "dersler",
                column: "OlusturanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ders_egitmenleri");

            migrationBuilder.DropTable(
                name: "dersler");

            migrationBuilder.DropTable(
                name: "akademik_donemler");
        }
    }
}
