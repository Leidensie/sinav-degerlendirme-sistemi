using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sds.Infrastructure.Veritabani.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Ders kodu artık Türkçe harfleri ASCII karşılığına indirerek saklanıyor (DersKodu.Normallestir). Eski biçimle
    /// (BİL301) kaydedilmiş kodlar dönüştürülür. Aynı dönemde dönüşünce çakışacak bir kod varsa (BİL301 ve BIL301)
    /// o satır olduğu gibi bırakılır; migration bu yüzden başarısız olmaz.
    /// </summary>
    public partial class DersKoduAscii : Migration
    {
        private const string Donustur = "upper(translate({0}, 'ıiİşŞğĞüÜöÖçÇ', 'IIISSGGUUOOCC'))";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            var yeni = string.Format(Donustur, "d.\"Kod\"");
            var diger = string.Format(Donustur, "x.\"Kod\"");
            migrationBuilder.Sql($"""
                UPDATE dersler d SET "Kod" = {yeni}
                WHERE d."Kod" <> {yeni}
                  AND NOT EXISTS (
                    SELECT 1 FROM dersler x
                    WHERE x."AkademikDonemId" = d."AkademikDonemId" AND x."Id" <> d."Id" AND {diger} = {yeni});
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Geri dönüşte eski Türkçe yazılış bilinmediği için kodlar ASCII kalır.
        }
    }
}
