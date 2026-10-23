using ClosedXML.Excel;
using Sds.Application.SinifListesi;
using Sds.Domain.Ogrenciler;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>Başlık satırındaki öğrenci no ve ad (birleşik ya da ayrı ad + soyad) sütunları.</summary>
internal sealed record OgrenciSutunlari(int? No, int? AdSoyad, int? Ad, int? Soyad)
{
    public static OgrenciSutunlari Bul(IReadOnlyDictionary<int, string> normalBasliklar, BaslikEslemeAyari ayar)
    {
        var adSoyad = ExcelOkuma.SutunBul(normalBasliklar, ayar.AdSoyad);
        return new OgrenciSutunlari(
            ExcelOkuma.SutunBul(normalBasliklar, ayar.OgrenciNo),
            adSoyad,
            adSoyad is null ? ExcelOkuma.SutunBul(normalBasliklar, ayar.Ad) : null,
            adSoyad is null ? ExcelOkuma.SutunBul(normalBasliklar, ayar.Soyad) : null);
    }

    public bool AdVar => AdSoyad is not null || Ad is not null;

    public IEnumerable<int> Hepsi => new[] { No, AdSoyad, Ad, Soyad }.OfType<int>();

    public string NoOku(IXLRow satir) =>
        No is { } c ? OgrenciNoKurali.Normallestir(ExcelOkuma.Metin(satir.Cell(c))) : string.Empty;

    public string AdOku(IXLRow satir)
    {
        if (AdSoyad is { } birlesik)
        {
            return AdSoyadKurali.Normallestir(ExcelOkuma.Metin(satir.Cell(birlesik)));
        }

        return AdSoyadKurali.Birlestir(
            Ad is { } a ? ExcelOkuma.Metin(satir.Cell(a)) : null,
            Soyad is { } s ? ExcelOkuma.Metin(satir.Cell(s)) : null);
    }
}
