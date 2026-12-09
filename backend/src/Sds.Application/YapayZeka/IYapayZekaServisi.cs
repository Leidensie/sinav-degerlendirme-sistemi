using Sds.Application.OgrenmeCiktilari;
using Sds.Domain.Dersler;

namespace Sds.Application.YapayZeka;

/// <param name="Benzerlik">0–1 arası; 1 anlamca aynı.</param>
public record CiktiOnerisi(Guid OgrenmeCiktisiId, decimal Benzerlik);

/// <summary>Arayüzün "Yapay Zeka Yorumu" kartı için: servis yoksa kart "Yakında" rozetiyle görünür.</summary>
public record YapayZekaDurumu(bool Yapilandirildi, string Mesaj);

/// <param name="BasariYuzdesi">Çıktının başarı yüzdesi (analizdeki gibi).</param>
public record CiktiOzeti(string Aciklama, decimal BasariYuzdesi);

/// <summary>Sınav analizinin yapay zekaya gidecek özeti (öğrenci kişisel verisi içermez).</summary>
public record SinavYorumuIstegi(
    string DersKodu,
    string DersAdi,
    SinavTuru SinavTuru,
    int GirenSayisi,
    decimal Ortalama,
    decimal BasariOrani,
    IReadOnlyList<CiktiOzeti> Ciktilar);

/// <param name="Uretildi">false ise <paramref name="Metin"/> kullanıcıya gösterilecek açıklamadır.</param>
public record SinavYorumu(bool Uretildi, string Metin);

/// <summary>
/// Yapay zeka servisi (GEREKSINIMLER §12). API'yi okul daha sonra verecek (<c>YapayZeka:ApiUrl</c>, <c>YapayZeka:ApiKey</c>);
/// o zamana kadar <see cref="BosYapayZekaServisi"/> kullanılır. Gerçek uygulama yalnız bu arayüzü uygular ve DI kaydı değişir.
/// </summary>
public interface IYapayZekaServisi
{
    bool Yapilandirildi { get; }

    YapayZekaDurumu Durum { get; }

    /// <summary>Analiz raporundaki "Yapay Zeka Yorumu": sınav sonuçlarının kısa, Türkçe değerlendirmesi.</summary>
    Task<SinavYorumu> SinavYorumuUretAsync(SinavYorumuIstegi istek, CancellationToken ct = default);

    /// <summary>
    /// Hoca yeni bir öğrenme çıktısı yazarken, dersin katalogundaki anlamca benzer çıktıları önerir (en benzer önce). Hoca öneriyi
    /// seçerse çıktı aynı kimlikle eklenir; otomatik birleştirme yapılmaz.
    /// </summary>
    Task<IReadOnlyList<CiktiOnerisi>> BenzerCiktilariOnerAsync(string metin, IReadOnlyList<KaynakCiktisi> katalog, CancellationToken ct = default);
}

/// <summary>Yapay zeka servisi yapılandırılana kadar: yorum ve öneri yok.</summary>
public sealed class BosYapayZekaServisi : IYapayZekaServisi
{
    public const string YapilandirilmadiMesaji = "Yapay zeka servisi henüz yapılandırılmadı.";

    public bool Yapilandirildi => false;

    public YapayZekaDurumu Durum => new(false, YapilandirilmadiMesaji);

    public Task<SinavYorumu> SinavYorumuUretAsync(SinavYorumuIstegi istek, CancellationToken ct = default) =>
        Task.FromResult(new SinavYorumu(false, YapilandirilmadiMesaji));

    public Task<IReadOnlyList<CiktiOnerisi>> BenzerCiktilariOnerAsync(string metin, IReadOnlyList<KaynakCiktisi> katalog, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CiktiOnerisi>>([]);
}
