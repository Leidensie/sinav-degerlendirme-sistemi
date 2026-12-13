using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;

namespace Sds.Application.OgrenmeCiktilari;

/// <summary>"Öğrenme Çıktılarını Getir" listesindeki çıktı.</summary>
/// <param name="Kullanimlar">Kullanıldığı sınavlar ("2026-2027 Güz · Vize"), yeniden eskiye.</param>
public record KaynakCiktisi(Guid Id, string Aciklama, IReadOnlyList<string> Kullanimlar);

/// <summary>
/// Bir dersin önceden tanımlanmış öğrenme çıktılarının kaynağı (GEREKSINIMLER §7.5). Şimdilik sistemdeki önceki sınavlar; ileride
/// Bologna sistemi gibi bir dış kaynak bu arayüzün başka bir uygulaması olarak eklenebilir.
/// </summary>
public interface IOgrenmeCiktisiKaynagi
{
    /// <summary>Aynı ders kodunun (bu yıl ya da geçmiş yıllar) en az bir sınavında kullanılmış çıktıları, en son metinleriyle.</summary>
    Task<IReadOnlyList<KaynakCiktisi>> DersinCiktilariAsync(string dersKodu, CancellationToken ct = default);
}

/// <summary>"Önceki sınavdan kopyala" için aynı ders kodunun başka bir sınavı.</summary>
public record KopyaKaynagi(Guid SinavId, string Yil, Donem Donem, SinavTuru Tur, int? SoruSayisi, IReadOnlyList<KopyaCiktisi> Ciktilar);

/// <param name="Aciklama">Katalogdaki en son metin.</param>
public record KopyaCiktisi(Guid OgrenmeCiktisiId, string Aciklama, IReadOnlyList<int> Sorular);

public interface IOgrenmeCiktisiDeposu
{
    Task<IReadOnlyList<OgrenmeCiktisi>> IdlerleGetirAsync(IReadOnlyCollection<Guid> idler, CancellationToken ct = default);

    void Ekle(OgrenmeCiktisi cikti);

    /// <summary>Verilen ders kodlarının katalogdaki tüm çıktıları (izlenen; ders verisi aktarımı günceller).</summary>
    Task<IReadOnlyList<OgrenmeCiktisi>> DersKodlarininCiktilariAsync(IReadOnlyCollection<string> kodlar, CancellationToken ct = default);

    /// <summary>Aynı ders kodunun çıktısı girilmiş diğer sınavları (yeniden eskiye).</summary>
    Task<IReadOnlyList<KopyaKaynagi>> KopyaKaynaklariAsync(string dersKodu, Guid haricSinavId, CancellationToken ct = default);
}
