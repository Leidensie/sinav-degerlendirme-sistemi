using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Dersler;

public interface IDersDeposu
{
    /// <summary>Dersi akademik dönemi ve eğitmenleriyle birlikte getirir.</summary>
    Task<Ders?> GetirAsync(Guid id, CancellationToken ct = default);

    /// <summary>Kullanıcının eğitmen olduğu, verilen akademik yıldaki (iki dönem) dersler, akademik dönemleriyle.</summary>
    Task<IReadOnlyList<Ders>> EgitmeninDersleriAsync(Guid kullaniciId, string yil, CancellationToken ct = default);

    /// <summary>Kullanıcının eğitmen olduğu derslerin bulunduğu akademik yıllar ("2026-2027").</summary>
    Task<IReadOnlyList<string>> EgitmeninYillariAsync(Guid kullaniciId, CancellationToken ct = default);

    /// <summary><paramref name="normalKod"/> <see cref="DersKodu.Normallestir"/> ile normalleştirilmiş olmalıdır.</summary>
    Task<bool> KodVarMiAsync(Guid akademikDonemId, string normalKod, CancellationToken ct = default);

    /// <summary>Bir akademik yıldaki (iki dönem) tüm dersler, akademik dönemleri ve eğitmenleriyle (yönetim paneli).</summary>
    Task<IReadOnlyList<Ders>> YilinDersleriAsync(string yil, CancellationToken ct = default);

    /// <summary>Dersi olan tüm akademik yıllar.</summary>
    Task<IReadOnlyList<string>> TumYillarAsync(CancellationToken ct = default);

    /// <summary>Kullanıcı kimliği → eğitmeni olduğu ders sayısı.</summary>
    Task<IReadOnlyDictionary<Guid, int>> EgitmenDersSayilariAsync(CancellationToken ct = default);

    Task<bool> EgitmenMiAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default);

    void Ekle(Ders ders);

    void Sil(Ders ders);
}

/// <summary>Derse girilmiş (taslak ya da tamamlanmış) bir sınav.</summary>
public record DersSinavOzeti(SinavTuru Tur, SinavFormati Format, SinavDurumu Durum, int TamamlananAdim);

/// <summary>Derste hangi sınavların olduğunu söyler (kart durumları, dönem değerlendirme ve silme kuralı).</summary>
public interface IDersSinavSorgusu
{
    Task<IReadOnlyList<DersSinavOzeti>> SinavlarAsync(Guid dersId, CancellationToken ct = default);
}

public interface IAkademikDonemDeposu
{
    Task<AkademikDonem?> GetirAsync(string yil, Donem donem, CancellationToken ct = default);

    void Ekle(AkademikDonem donem);
}
