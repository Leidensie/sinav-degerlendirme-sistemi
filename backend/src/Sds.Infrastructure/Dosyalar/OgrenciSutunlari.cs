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

    public string NoOku(TabloSayfasi sayfa, int satir) =>
        No is { } c ? OgrenciNoKurali.Normallestir(ExcelOkuma.Metin(sayfa[satir, c])) : string.Empty;

    public string AdOku(TabloSayfasi sayfa, int satir)
    {
        if (AdSoyad is { } birlesik)
        {
            return AdSoyadKurali.Normallestir(ExcelOkuma.Metin(sayfa[satir, birlesik]));
        }

        return AdSoyadKurali.Birlestir(
            Ad is { } a ? ExcelOkuma.Metin(sayfa[satir, a]) : null,
            Soyad is { } s ? ExcelOkuma.Metin(sayfa[satir, s]) : null);
    }
}
