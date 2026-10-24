using Sds.Application.OgrenmeCiktilari;

namespace Sds.Application.YapayZeka;

/// <param name="Benzerlik">0–1 arası; 1 anlamca aynı.</param>
public record CiktiOnerisi(Guid OgrenmeCiktisiId, decimal Benzerlik);

/// <summary>
/// Yapay zeka servisi (GEREKSINIMLER §12). API'yi okul daha sonra verecek; o zamana kadar <see cref="BosYapayZekaServisi"/> kullanılır.
/// Sınav yorumu (analiz raporundaki "Yapay Zeka Yorumu" kartı) Aşama 11'de bu arayüze eklenecek.
/// </summary>
public interface IYapayZekaServisi
{
    bool Yapilandirildi { get; }

    /// <summary>
    /// Hoca yeni bir öğrenme çıktısı yazarken, dersin katalogundaki anlamca benzer çıktıları önerir (en benzer önce). Hoca öneriyi
    /// seçerse çıktı aynı kimlikle eklenir; otomatik birleştirme yapılmaz.
    /// </summary>
    Task<IReadOnlyList<CiktiOnerisi>> BenzerCiktilariOnerAsync(string metin, IReadOnlyList<KaynakCiktisi> katalog, CancellationToken ct = default);
}

/// <summary>Yapay zeka servisi yapılandırılana kadar: öneri yok.</summary>
public sealed class BosYapayZekaServisi : IYapayZekaServisi
{
    public bool Yapilandirildi => false;

    public Task<IReadOnlyList<CiktiOnerisi>> BenzerCiktilariOnerAsync(string metin, IReadOnlyList<KaynakCiktisi> katalog, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<CiktiOnerisi>>([]);
}
