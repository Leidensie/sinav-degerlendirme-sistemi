using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    public partial class OgrenmeCiktilari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AnalizKurallari",
                table: "sinavlar",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TamamlanmaTarihi",
                table: "sinavlar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ogrenme_ciktilari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DersKodu = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    OlusturanId = table.Column<Guid>(type: "uuid", nullable: false),
                    OlusturmaTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    GuncellemeTarihi = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ogrenme_ciktilari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ogrenme_ciktilari_kullanicilar_OlusturanId",
                        column: x => x.OlusturanId,
                        principalTable: "kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "sinav_kitapcik_eslemeleri",
                columns: table => new
                {
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kitapcik = table.Column<string>(type: "character varying(1)", maxLength: 1, nullable: false),
                    ASorulari = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_kitapcik_eslemeleri", x => new { x.SinavId, x.Kitapcik });
                    table.ForeignKey(
                        name: "FK_sinav_kitapcik_eslemeleri_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sinav_ciktilari",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SinavId = table.Column<Guid>(type: "uuid", nullable: false),
                    OgrenmeCiktisiId = table.Column<Guid>(type: "uuid", nullable: false),
                    Sira = table.Column<int>(type: "integer", nullable: false),
                    Aciklama = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Sorular = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sinav_ciktilari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sinav_ciktilari_ogrenme_ciktilari_OgrenmeCiktisiId",
                        column: x => x.OgrenmeCiktisiId,
                        principalTable: "ogrenme_ciktilari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sinav_ciktilari_sinavlar_SinavId",
                        column: x => x.SinavId,
                        principalTable: "sinavlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ogrenme_ciktilari_DersKodu",
                table: "ogrenme_ciktilari",
                column: "DersKodu");

            migrationBuilder.CreateIndex(
                name: "IX_ogrenme_ciktilari_OlusturanId",
                table: "ogrenme_ciktilari",
                column: "OlusturanId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_ciktilari_OgrenmeCiktisiId",
                table: "sinav_ciktilari",
                column: "OgrenmeCiktisiId");

            migrationBuilder.CreateIndex(
                name: "IX_sinav_ciktilari_SinavId_OgrenmeCiktisiId",
                table: "sinav_ciktilari",
                columns: new[] { "SinavId", "OgrenmeCiktisiId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sinav_ciktilari");

            migrationBuilder.DropTable(
                name: "sinav_kitapcik_eslemeleri");

            migrationBuilder.DropTable(
                name: "ogrenme_ciktilari");

            migrationBuilder.DropColumn(
                name: "AnalizKurallari",
                table: "sinavlar");

            migrationBuilder.DropColumn(
                name: "TamamlanmaTarihi",
                table: "sinavlar");
        }
    }
}
