using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Sds.Application.Raporlama;
using Sds.Domain;

namespace Sds.Infrastructure.Raporlar;

internal static partial class RaporYardimcisi
{
    [GeneratedRegex("[^A-Z0-9]+")]
    private static partial Regex GecersizKarakter();

    /// <summary>ASCII dosya adı parçası: "BİL 301" → "BIL_301".</summary>
    public static string DosyaAdiParcasi(string metin) => GecersizKarakter().Replace(TurkceMetin.AsciiBuyukHarf(metin), "_").Trim('_');

    public static RaporDosyasi Kaydet(XLWorkbook kitap, string dosyaAdi)
    {
        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return new RaporDosyasi(dosyaAdi, RaporDosyasi.ExcelTuru, akis.ToArray());
    }

    /// <summary>Öğrenci numarası metin olarak yazılır (baştaki sıfırlar korunur).</summary>
    public static void MetinYaz(IXLCell hucre, string metin)
    {
        hucre.Style.NumberFormat.Format = "@";
        hucre.Value = metin;
    }

    /// <summary>Sınav tarihi raporlarda gün.ay.yıl metni olarak yazılır; girilmemişse <c>null</c>.</summary>
    public static string? TarihYaz(DateOnly? tarih) =>
        tarih?.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.InvariantCulture);

    public static void BaslikSatiri(IXLRow satir, int sutunSayisi)
    {
        var aralik = satir.Cells(1, sutunSayisi);
        aralik.Style.Font.Bold = true;
        aralik.Style.Fill.BackgroundColor = XLColor.FromHtml("#FDE68A");
        aralik.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
    }
}
