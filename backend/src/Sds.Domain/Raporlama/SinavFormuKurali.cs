using Sds.Domain.Notlandirma;
using Sds.Domain.Puanlama;

namespace Sds.Domain.Raporlama;

/// <summary>Formdaki bir öğrenci.</summary>
/// <param name="HamPuan">Ham puan (soru puanlarının toplamı ya da elle girilen ham puan); sınava girmediyse boş.</param>
/// <param name="Puan">Düzeltilmiş puan (ek not kalemleri ve elle düzeltme dahil); sınava girmediyse boş. Formun istatistikleri bundan hesaplanır.</param>
/// <param name="SoruPuanlari">A kitapçığı soru sırasıyla alınan puanlar; soru bazlı verisi yoksa (elle puan, yalnız toplam) boş.</param>
public record FormOgrencisi(string OgrenciNo, string AdSoyad, decimal? HamPuan, decimal? Puan, IReadOnlyList<decimal>? SoruPuanlari);

/// <param name="Yuzde">Sınava girenlere oranı; kimse girmediyse boş.</param>
public record FormAraligi(string Etiket, int Alt, int Ust, int Sayi, decimal? Yuzde);

/// <param name="SinifOrtalamasi">Soru bazlı verisi olan öğrencilerin o sorudan aldığı ortalama puan.</param>
/// <param name="Basari">Sorunun başarı yüzdesi (çoktan seçmelide doğru oranı, açık uçluda ortalama / tam puan).</param>
/// <param name="Zorluk">1 (Çok Kolay) … 5 (Çok Zor); başarı hesaplanamıyorsa boş.</param>
public record FormSorusu(int SoruNo, decimal Puan, decimal? SinifOrtalamasi, decimal? Basari, int? Zorluk);

/// <summary>İyi / Orta / Kötü kağıt: seçilen öğrenci ve soru bazlı puanları.</summary>
public record FormKagidi(string OgrenciNo, string AdSoyad, decimal Puan, IReadOnlyList<decimal> SoruPuanlari);

/// <param name="Ortalama">Düzeltilmiş puan ortalaması (girenler).</param>
/// <param name="HamOrtalama">Ham puanı olan girenlerin ham puan ortalaması; Liste sayfasında gösterilir.</param>
/// <param name="OrtalamaDusukHaric">100 üzerinden 0–15 aralığındaki öğrenciler hariç ortalama.</param>
/// <param name="SoruBazliOgrenciSayisi">Soru ortalamalarına ve İOK seçimine katılan öğrenci sayısı.</param>
public record SinavFormuHesabi(
    int Toplam,
    int Giren,
    int Girmeyen,
    decimal? Ortalama,
    decimal? HamOrtalama,
    decimal? OrtalamaDusukHaric,
    decimal? StdSapma,
    IReadOnlyList<FormAraligi> Araliklar,
    IReadOnlyList<FormSorusu> Sorular,
    int SoruBazliOgrenciSayisi,
    FormKagidi? Iyi,
    FormKagidi? Orta,
    FormKagidi? Kotu);

/// <summary>Zorluk derecesi alt sınırları (soru başarı yüzdesi): ≥ ÇokKolay → 1, ≥ Kolay → 2, ≥ Orta → 3, ≥ Zor → 4, altı → 5.</summary>
public record ZorlukEsikleri(decimal CokKolay, decimal Kolay, decimal Orta, decimal Zor)
{
    public static readonly ZorlukEsikleri Varsayilan = new(80, 60, 40, 20);
}

/// <summary>
/// "TF-BM-SBA-01 – Sınav Başarısı Analiz ve Değerlendirme Formu" hesapları (GEREKSINIMLER §9.3), saf fonksiyonlar.
/// <list type="bullet">
/// <item>Puan aralıkları 100 üzerindendir (maks. puan 100 değilse <see cref="HarfNotuKurali.YuzlukPuan"/> ile ölçeklenir); yüzde = sayı / giren.</item>
/// <item>Ortalama, standart sapma ve aralıklar düzeltilmiş puandandır (ek not kalemleri dahil); ham puan ortalaması ayrıca verilir.</item>
/// <item>Ortalama ve standart sapma (n−1) sınavın kendi ölçeğindedir; "0–15 hariç" ortalama 100 üzerinden son aralığa (0–15) düşenleri dışarıda bırakır.</item>
/// <item>Soru sınıf ortalaması ve İyi/Orta/Kötü kağıt yalnız soru bazlı verisi olan öğrencilerden. İyi = en yüksek, Kötü = en düşük,
/// Orta = sınıf ortalamasına en yakın puan; eşitlikte küçük öğrenci numarası seçilir.</item>
/// <item>Değerler hesaplanmış olarak yazılır (formül yok); mevcut sistemdeki "#DEĞER!" başlık hatası böylece oluşmaz.</item>
/// </list>
/// </summary>
public static class SinavFormuKurali
{
    public static readonly IReadOnlyList<(int Alt, int Ust)> AralikSinirlari =
        [(88, 100), (80, 87), (73, 79), (66, 72), (60, 65), (55, 59), (50, 54), (16, 49), (0, 15)];

    public static SinavFormuHesabi Hesapla(
        IReadOnlyList<FormOgrencisi> ogrenciler,
        IReadOnlyList<decimal> soruPuanlari,
        decimal maksPuan,
        IReadOnlyList<decimal?> soruBasarilari,
        ZorlukEsikleri? esikler = null)
    {
        if (soruBasarilari.Count != soruPuanlari.Count)
        {
            throw new ArgumentException("Soru başarıları soru sayısıyla aynı uzunlukta olmalı.", nameof(soruBasarilari));
        }

        esikler ??= ZorlukEsikleri.Varsayilan;
        var girenler = ogrenciler.Where(o => o.Puan is not null).ToList();
        var puanlar = girenler.Select(o => o.Puan!.Value).ToList();
        var hamlar = girenler.Where(o => o.HamPuan is not null).Select(o => o.HamPuan!.Value).ToList();
        var ozet = OzetIstatistik.Hesapla(ogrenciler.Count, puanlar);
        var yuzlukler = puanlar.Select(p => HarfNotuKurali.YuzlukPuan(p, maksPuan)).ToList();

        var araliklar = AralikSinirlari.Select(a =>
        {
            var sayi = yuzlukler.Count(p => Aralik(p) == a);
            return new FormAraligi($"{a.Alt}–{a.Ust}", a.Alt, a.Ust, sayi, girenler.Count == 0 ? null : (decimal)sayi / girenler.Count * 100);
        }).ToList();

        var haric = puanlar.Where((_, i) => Aralik(yuzlukler[i]) != AralikSinirlari[^1]).ToList();

        var soruBazli = girenler.Where(o => o.SoruPuanlari is not null && o.SoruPuanlari.Count == soruPuanlari.Count).ToList();
        var sorular = soruPuanlari.Select((p, i) => new FormSorusu(
            i + 1,
            p,
            soruBazli.Count == 0 ? null : soruBazli.Average(o => o.SoruPuanlari![i]),
            soruBasarilari[i],
            Zorluk(soruBasarilari[i], esikler))).ToList();

        FormKagidi? Kagit(FormOgrencisi? o) => o is null ? null : new FormKagidi(o.OgrenciNo, o.AdSoyad, o.Puan!.Value, o.SoruPuanlari!);
        var sirali = soruBazli.OrderBy(o => o.OgrenciNo, StringComparer.Ordinal).ToList();
        var iyi = sirali.OrderByDescending(o => o.Puan).FirstOrDefault();
        var kotu = sirali.OrderBy(o => o.Puan).FirstOrDefault();
        var orta = ozet.Ortalama is { } ort ? sirali.OrderBy(o => Math.Abs(o.Puan!.Value - ort)).FirstOrDefault() : null;

        return new SinavFormuHesabi(
            ogrenciler.Count,
            girenler.Count,
            ogrenciler.Count - girenler.Count,
            ozet.Ortalama,
            hamlar.Count == 0 ? null : hamlar.Average(),
            haric.Count == 0 ? null : haric.Average(),
            ozet.StdSapma,
            araliklar,
            sorular,
            soruBazli.Count,
            Kagit(iyi),
            Kagit(orta),
            Kagit(kotu));
    }

    /// <summary>Sorunun zorluk derecesi (1 Çok Kolay … 5 Çok Zor); başarı hesaplanamıyorsa boş.</summary>
    public static int? Zorluk(decimal? basari, ZorlukEsikleri esikler) => basari switch
    {
        null => null,
        { } b when b >= esikler.CokKolay => 1,
        { } b when b >= esikler.Kolay => 2,
        { } b when b >= esikler.Orta => 3,
        { } b when b >= esikler.Zor => 4,
        _ => 5,
    };

    public static string ZorlukAdi(int derece) => derece switch
    {
        1 => "Çok Kolay",
        2 => "Kolay",
        3 => "Orta",
        4 => "Zor",
        5 => "Çok Zor",
        _ => throw new ArgumentOutOfRangeException(nameof(derece)),
    };

    /// <summary>100 üzerinden puanın aralığı; alt sınırı puandan büyük olmayan ilk aralık (ondalıklı puan da alttakine düşer).</summary>
    private static (int Alt, int Ust) Aralik(decimal yuzluk) =>
        AralikSinirlari.FirstOrDefault(a => yuzluk >= a.Alt, AralikSinirlari[^1]);
}
