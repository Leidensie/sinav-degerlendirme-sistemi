using Sds.Application.Analiz;
using Sds.Application.IslemKayitlari;
using Sds.Application.Ortak;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.YapayZeka;

public record KitapcikOnizlemesiDto(string Kitapcik, IReadOnlyList<SoruMetni> Sorular, IReadOnlyList<string> Uyarilar, string? Model);

public record KitapcikMetniIstegi(string? Kitapcik, IReadOnlyList<SoruMetni>? Sorular);

public record KitapcikMetinleriDto(IReadOnlyList<KitapcikMetni> Kitapciklar);

public record CiktiOnerisiIstegi(IReadOnlyList<CiktiMetni>? Ciktilar);

public record DegerlendirmeIstegi(string? Metin);

public record DegerlendirmeDto(string? Metin);

/// <summary>
/// Yapay zeka destekli işler (GEREKSINIMLER-v2 §8): sınavı yükler, yalnız gerekli metin ve toplu sayıları servise verir (öğrenci adı ve
/// numarası gönderilmez), yanıtı <see cref="OneriTemizleyici"/> ile denetler ve önizleme olarak döner. Kullanılan model adı işlem kaydına eklenir.
/// Kalıcı olan yalnız öğretim elemanının onayladıklarıdır: soru metinleri ve değerlendirme metni.
/// </summary>
public class YapayZekaIslemServisi(
    IYapayZekaServisi yapayZeka,
    ISinavDeposu sinavlar,
    SinavAnalizServisi analiz,
    IBirimIs birimIs,
    IslemBaglami baglam,
    TimeProvider saat)
{
    public const int EnBuyukDosya = 15 * 1024 * 1024;

    private static readonly Dictionary<string, string> Turler = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
    };

    /// <summary>(a) Kitapçığı ayrıştırır; sonuç kaydedilmez, önizlemede düzeltilip <see cref="MetniKaydetAsync"/> ile onaylanır.</summary>
    public async Task<KitapcikOnizlemesiDto> KitapcikAyristirAsync(
        Guid dersId, SinavTuru tur, string? kitapcik, string dosyaAdi, Stream icerik, long uzunluk, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        if (sinav.AcikUclu || sinav.Durum != SinavDurumu.Taslak)
        {
            throw new IsKuraliHatasi("Soru kitapçığı yalnız taslaktaki çoktan seçmeli sınava yüklenir.");
        }

        var harf = Harf(kitapcik);
        if (!Turler.TryGetValue(Path.GetExtension(dosyaAdi), out var icerikTuru))
        {
            throw new IsKuraliHatasi("Soru kitapçığı PDF ya da DOCX olmalıdır.");
        }

        if (uzunluk <= 0 || uzunluk > EnBuyukDosya)
        {
            throw new IsKuraliHatasi($"Dosya boş ya da {EnBuyukDosya / 1024 / 1024} MB'tan büyük.");
        }

        using var bellek = new MemoryStream();
        await icerik.CopyToAsync(bellek, ct);
        Model();
        var sonuc = await yapayZeka.KitapcikAyristirAsync(new KitapcikBelgesi(dosyaAdi, icerikTuru, bellek.ToArray()), ct);
        if (sonuc.Sorular.Count == 0)
        {
            throw new YapayZekaHatasi("Kitapçıkta soru bulunamadı. Dosyanın soru kitapçığı olduğundan emin olun ya da anahtarı elle girin.");
        }

        return new KitapcikOnizlemesiDto(harf, sonuc.Sorular.OrderBy(s => s.SoruNo).ToList(), sonuc.Uyarilar, yapayZeka.Durum.Model);
    }

    public async Task<KitapcikMetinleriDto> MetinleriGetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        new((await sinavlar.GetirVeyaHataAsync(dersId, tur, ct)).KitapcikMetinleri);

    /// <summary>Önizlemede düzeltilen soruları kaydeder. Cevap anahtarına yazma arayüzdedir: anahtar ayrıca kaydedilip onaylanır.</summary>
    public async Task<KitapcikMetinleriDto> MetniKaydetAsync(Guid dersId, SinavTuru tur, KitapcikMetniIstegi istek, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        sinav.KitapcikMetniniKaydet(Harf(istek.Kitapcik), istek.Sorular ?? [], saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return new(sinav.KitapcikMetinleri);
    }

    /// <summary>(b) Kitapçığın A'ya soru ve şık eşlemesi önerisi; iki kitapçığın da metni kaydedilmiş olmalı.</summary>
    public async Task<IReadOnlyList<SoruEslemeOnerisi>> EslemeOnerAsync(Guid dersId, SinavTuru tur, string kitapcik, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var harf = Harf(kitapcik);
        if (harf == "A")
        {
            throw new IsKuraliHatasi("A kitapçığı eşleştirilmez; B, C ya da D seçin.");
        }

        var a = sinav.KitapcikMetni("A") ?? throw new IsKuraliHatasi("Önce A kitapçığının soru metinlerini yükleyip onaylayın.");
        var k = sinav.KitapcikMetni(harf) ?? throw new IsKuraliHatasi($"Önce {harf} kitapçığının soru metinlerini yükleyip onaylayın.");
        var n = sinav.SoruSayisi ?? a.Sorular.Count;

        // Metinleri birebir aynı sorular kesin eşlenir; hepsi öyleyse servis hiç çağrılmaz (anahtar yoksa da çalışır).
        var kesin = MetinEslestirici.Esle(a.Sorular, k.Sorular);
        if (kesin.All(e => e.Tam))
        {
            baglam.Ekle("Metinler birebir aynı, yapay zeka çağrılmadı");
            return OneriTemizleyici.Esleme(MetinEslestirici.Birlestir(kesin, []), n);
        }

        Model();
        // Servise yalnız kesin eşlenemeyen sorular ve henüz kullanılmamış A soruları gider (daha kısa istek, daha az karışıklık).
        var tamlar = kesin.Where(e => e.Tam).ToList();
        var kalanA = a.Sorular.Where(s => tamlar.All(e => e.ASoruNo != s.SoruNo)).ToList();
        var kalanK = k.Sorular.Where(s => tamlar.All(e => e.KitapcikSoruNo != s.SoruNo)).ToList();
        var oneriler = await yapayZeka.KitapcikEslemeOnerAsync(kalanA, harf, kalanK, ct);
        return OneriTemizleyici.Esleme(MetinEslestirici.Birlestir(kesin, oneriler), n);
    }

    /// <summary>(c) Soru–çıktı önerisi. Çıktılar henüz kaydedilmemiş olabilir; ekrandaki liste gönderilir. Sorular A kitapçığı metinleridir.</summary>
    public async Task<IReadOnlyList<SoruCiktiOnerisi>> CiktiOnerAsync(Guid dersId, SinavTuru tur, CiktiOnerisiIstegi istek, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var a = sinav.KitapcikMetni("A") ?? throw new IsKuraliHatasi(
            "Soru metinleri yok. Cevap anahtarı adımında soru kitapçığını yükleyip onaylayın ya da eşleştirmeyi elle yapın.");
        var ciktilar = (istek.Ciktilar ?? []).Where(c => !string.IsNullOrWhiteSpace(c.Aciklama)).ToList();
        if (ciktilar.Count == 0)
        {
            throw new IsKuraliHatasi("Öneri için önce öğrenme çıktılarını yazın.");
        }

        Model();
        var oneriler = await yapayZeka.SoruCiktiOnerAsync(a.Sorular, ciktilar, ct);
        return OneriTemizleyici.Cikti(oneriler, sinav.SoruSayisi ?? a.Sorular.Count, ciktilar.Max(c => c.Sira));
    }

    /// <summary>(d) Genel değerlendirme taslağı: analizin toplu sayılarından. Kaydedilmez.</summary>
    public async Task<DegerlendirmeDto> DegerlendirmeOnerAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var veri = sinav.AcikUclu ? AcikUcluVeri(await analiz.AcikUcluGetirAsync(dersId, tur, ct)) : CoktanSecmeliVeri(await analiz.GetirAsync(dersId, tur, ct), sinav);
        Model();
        return new(OneriTemizleyici.Metin(await yapayZeka.DegerlendirmeUretAsync(veri, ct)));
    }

    public async Task<DegerlendirmeDto> DegerlendirmeKaydetAsync(Guid dersId, SinavTuru tur, DegerlendirmeIstegi istek, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        sinav.DegerlendirmeyiKaydet(istek.Metin, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return new(sinav.Degerlendirme);
    }

    /// <summary>Analiz verisinden yapay zekaya gidecek özet; öğrenci listesi bilerek alınmaz.</summary>
    public static DegerlendirmeVerisi CoktanSecmeliVeri(SinavAnaliziDto a, Sinav sinav)
    {
        var metinler = sinav.KitapcikMetni("A")?.Sorular.ToDictionary(s => s.SoruNo, s => s.Metin) ?? [];
        return new DegerlendirmeVerisi(
            a.Genel.DersKodu,
            a.Genel.DersAdi,
            DersSilmeKurali.SinavTuruAdi(a.Genel.SinavTuru),
            "Çoktan seçmeli",
            a.Ozet.Giren,
            Yuvarla(a.Ozet.Ortalama),
            Yuvarla(a.BasariOrani),
            a.Kurallar.GecmeEsigi,
            a.Sorular.Select(s =>
            {
                var (sik, oran) = EnCokSecilenYanlis(s);
                return new DegerlendirmeSorusu(s.SoruNo, s.Puan, Yuvarla(s.DogruOrani), sik, oran, metinler.GetValueOrDefault(s.SoruNo));
            }).ToList(),
            a.Ciktilar.Select(c => new DegerlendirmeCiktisi(c.Kod, c.Aciklama, Yuvarla(c.Ortalama), Yuvarla(c.UlasanOrani), c.Sorular)).ToList());
    }

    public static DegerlendirmeVerisi AcikUcluVeri(AcikUcluAnaliziDto a) => new(
        a.Genel.DersKodu,
        a.Genel.DersAdi,
        DersSilmeKurali.SinavTuruAdi(a.Genel.SinavTuru),
        "Açık uçlu",
        a.Ozet.Giren,
        Yuvarla(a.Ozet.Ortalama),
        Yuvarla(a.BasariOrani),
        a.Kurallar.GecmeEsigi,
        a.Sorular.Select(s => new DegerlendirmeSorusu(s.SoruNo, s.TamPuan, Yuvarla(s.BasariYuzdesi), null, null, null)).ToList(),
        a.Ciktilar.Select(c => new DegerlendirmeCiktisi(c.Kod, c.Aciklama, Yuvarla(c.Ortalama), Yuvarla(c.UlasanOrani), c.Sorular)).ToList());

    /// <summary>
    /// Sorunun en çok seçilen yanlış şıkkı. Şık dağılımı A adlarıyla birleşikse ondan; değilse yalnız A kitapçığı grubundan (öbür
    /// kitapçıkların harfleri A ile aynı anlamda olmayabilir).
    /// </summary>
    private static (string? Sik, decimal? Oran) EnCokSecilenYanlis(SoruAnaliziDto s)
    {
        var a = s.Siklar.FirstOrDefault(k => k.Kitapcik == "A");
        if (a is null || a.OgrenciSayisi == 0)
        {
            return (null, null);
        }

        var yanlis = a.Sayilar.Where(p => p.Key != "-" && !a.DogruSiklar.Contains(p.Key) && p.Value > 0).OrderByDescending(p => p.Value).FirstOrDefault();
        return yanlis.Key is null ? (null, null) : (yanlis.Key, Math.Round((decimal)yanlis.Value / a.OgrenciSayisi * 100, 1));
    }

    private static decimal? Yuvarla(decimal? d) => d is { } x ? Math.Round(x, 1) : null;

    private static string Harf(string? kitapcik)
    {
        var harf = kitapcik?.Trim().ToUpperInvariant() ?? string.Empty;
        return harf is "A" or "B" or "C" or "D" ? harf : throw new IsKuraliHatasi("Kitapçık A, B, C ya da D olmalıdır.");
    }

    /// <summary>Model adı çağrıdan önce işlem kaydına eklenir: çağrı başarısız olsa da hangi modelle denendiği görünür.</summary>
    private void Model() => baglam.Ekle($"Model: {yapayZeka.Durum.Model ?? "yapılandırılmadı"}");
}
