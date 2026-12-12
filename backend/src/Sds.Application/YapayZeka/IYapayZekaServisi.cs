using Sds.Domain.Sinavlar;

namespace Sds.Application.YapayZeka;

/// <summary>Arayüz yapay zeka düğmelerini buna göre gösterir; servis yoksa manuel yollar çalışır.</summary>
/// <param name="Model">Kullanılan model adı (işlem kaydına da yazılır); yapılandırılmadıysa boş.</param>
public record YapayZekaDurumu(bool Yapilandirildi, string? Model, string Mesaj);

/// <summary>Yüklenen soru kitapçığı (PDF ya da DOCX).</summary>
public record KitapcikBelgesi(string DosyaAdi, string IcerikTuru, byte[] Icerik);

/// <param name="Uyarilar">Modelin bildirdiği okunamayan ya da belirsiz kısımlar.</param>
public record KitapcikAyristirmasi(IReadOnlyList<SoruMetni> Sorular, IReadOnlyList<string> Uyarilar);

/// <summary>B (C, D) kitapçığındaki bir sorunun A'daki karşılığı ve şık eşlemesi önerisi (§8b).</summary>
/// <param name="SikEslemesi">Kitapçığın şıklarının sırasıyla A'daki adları ("CABD"); şıklar aynı sıradaysa ya da belirsizse boş.</param>
public record SoruEslemeOnerisi(int KitapcikSoruNo, int? ASoruNo, string? SikEslemesi, string? Gerekce);

/// <summary>Çıktı önerisi için gönderilen dersin çıktısı (sınavdaki sırasıyla).</summary>
public record CiktiMetni(int Sira, string Aciklama);

/// <summary>Bir soru için birincil (ve varsa ikincil) çıktı önerisi (§8c); çıktılar <see cref="CiktiMetni.Sira"/> ile.</summary>
public record SoruCiktiOnerisi(int SoruNo, int? Birincil, int? Ikincil, string? Gerekce);

/// <summary>Analizin yapay zekaya giden özeti (§8d). Öğrenci adı ya da numarası içermez: yalnız toplu sayılar ve soru/çıktı metinleri.</summary>
public record DegerlendirmeVerisi(
    string DersKodu,
    string DersAdi,
    string SinavTuru,
    string Format,
    int Giren,
    decimal? Ortalama,
    decimal? BasariOrani,
    decimal GecmeEsigi,
    IReadOnlyList<DegerlendirmeSorusu> Sorular,
    IReadOnlyList<DegerlendirmeCiktisi> Ciktilar);

/// <param name="Basari">Doğru oranı (çoktan seçmeli) ya da ortalama/tam puan (açık uçlu), %.</param>
/// <param name="EnCokSecilenYanlis">En çok seçilen yanlış şık (A adıyla) ve seçenlerin oranı (%); yoksa boş.</param>
public record DegerlendirmeSorusu(int SoruNo, decimal Puan, decimal? Basari, string? EnCokSecilenYanlis, decimal? YanlisOrani, string? Metin);

public record DegerlendirmeCiktisi(string Kod, string Aciklama, decimal? Basari, decimal? UlasanOrani, IReadOnlyList<int> Sorular);

/// <summary>Yapay zeka servisi kullanılamadı (yapılandırılmadı, zaman aşımı, kota, geçersiz yanıt). Kullanıcıya mesajıyla gösterilir (503).</summary>
public class YapayZekaHatasi(string mesaj) : Exception(mesaj);

/// <summary>
/// Yapay zeka servisi (GEREKSINIMLER-v2 §8). Uygulaması Infrastructure'da (Google Gemini); anahtar yalnız ortam değişkenindedir
/// (<c>YapayZeka__ApiKey</c>). Hiçbir sonuç kendiliğinden kesinleşmez: hepsi önizleme olarak döner, öğretim elemanı düzenleyip onaylar.
/// Kullanılamazsa <see cref="YapayZekaHatasi"/> fırlatılır.
/// </summary>
public interface IYapayZekaServisi
{
    YapayZekaDurumu Durum { get; }

    /// <summary>(a) Soru kitapçığından soru numarası, metin, şıklar, (işaretliyse) doğru cevap ve puan.</summary>
    Task<KitapcikAyristirmasi> KitapcikAyristirAsync(KitapcikBelgesi belge, CancellationToken ct = default);

    /// <summary>(b) Kitapçığın her sorusu için A'daki karşılığı ve şık eşlemesi.</summary>
    Task<IReadOnlyList<SoruEslemeOnerisi>> KitapcikEslemeOnerAsync(
        IReadOnlyList<SoruMetni> aSorulari, string kitapcik, IReadOnlyList<SoruMetni> kitapcikSorulari, CancellationToken ct = default);

    /// <summary>(c) Her soru için birincil/ikincil öğrenme çıktısı ve kısa gerekçe.</summary>
    Task<IReadOnlyList<SoruCiktiOnerisi>> SoruCiktiOnerAsync(IReadOnlyList<SoruMetni> sorular, IReadOnlyList<CiktiMetni> ciktilar, CancellationToken ct = default);

    /// <summary>(d) Sınavın genel değerlendirmesi ve gerekçeli iyileştirme önerileri (Türkçe düz metin).</summary>
    Task<string> DegerlendirmeUretAsync(DegerlendirmeVerisi veri, CancellationToken ct = default);
}

/// <summary>Anahtar yapılandırılmadığında: her çağrı açık bir mesajla reddedilir, manuel yollar çalışır.</summary>
public sealed class BosYapayZekaServisi : IYapayZekaServisi
{
    public const string YapilandirilmadiMesaji =
        "Yapay zeka servisi yapılandırılmadı (YapayZeka__ApiKey). Bu adımı elle tamamlayabilirsiniz.";

    public YapayZekaDurumu Durum => new(false, null, YapilandirilmadiMesaji);

    public Task<KitapcikAyristirmasi> KitapcikAyristirAsync(KitapcikBelgesi belge, CancellationToken ct = default) =>
        throw new YapayZekaHatasi(YapilandirilmadiMesaji);

    public Task<IReadOnlyList<SoruEslemeOnerisi>> KitapcikEslemeOnerAsync(
        IReadOnlyList<SoruMetni> aSorulari, string kitapcik, IReadOnlyList<SoruMetni> kitapcikSorulari, CancellationToken ct = default) =>
        throw new YapayZekaHatasi(YapilandirilmadiMesaji);

    public Task<IReadOnlyList<SoruCiktiOnerisi>> SoruCiktiOnerAsync(
        IReadOnlyList<SoruMetni> sorular, IReadOnlyList<CiktiMetni> ciktilar, CancellationToken ct = default) =>
        throw new YapayZekaHatasi(YapilandirilmadiMesaji);

    public Task<string> DegerlendirmeUretAsync(DegerlendirmeVerisi veri, CancellationToken ct = default) =>
        throw new YapayZekaHatasi(YapilandirilmadiMesaji);
}
