using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Dersler;

/// <summary>Kullanıcının dersteki yeri: dersin sorumlu eğitmeni ya da yardımcısı.</summary>
public enum DersteRol
{
    Egitmen,
    Yardimci,

    /// <summary>Dersle bağı olmayan bölüm başkanı ya da Dekanlık: yalnız gönderilmiş raporu salt okunur görür (§4).</summary>
    Okuyucu,
}

public interface IDersDeposu
{
    /// <summary>Dersi akademik dönemi, eğitmenleri ve yardımcılarıyla birlikte getirir.</summary>
    Task<Ders?> GetirAsync(Guid id, CancellationToken ct = default);

    /// <summary>Kullanıcının eğitmen ya da yardımcı olduğu, verilen akademik yıldaki (iki dönem) dersler.</summary>
    Task<IReadOnlyList<Ders>> KullanicininDersleriAsync(Guid kullaniciId, string yil, CancellationToken ct = default);

    /// <summary>Kullanıcının eğitmen ya da yardımcı olduğu derslerin akademik yılları ("2026-2027").</summary>
    Task<IReadOnlyList<string>> KullanicininYillariAsync(Guid kullaniciId, CancellationToken ct = default);

    /// <summary>Bölümün verilen akademik yıldaki dersleri, akademik dönemleri, eğitmenleri ve yardımcılarıyla.</summary>
    Task<IReadOnlyList<Ders>> BolumunDersleriAsync(Guid bolumId, string yil, CancellationToken ct = default);

    /// <summary>Bölümün dersi olan akademik yılları.</summary>
    Task<IReadOnlyList<string>> BolumunYillariAsync(Guid bolumId, CancellationToken ct = default);

    /// <summary><paramref name="normalKod"/> <see cref="DersKodu.Normallestir"/> ile normalleştirilmiş olmalıdır.</summary>
    Task<bool> KodVarMiAsync(Guid akademikDonemId, string normalKod, CancellationToken ct = default);

    /// <summary>Kullanıcı kimliği → eğitmeni olduğu ders sayısı.</summary>
    Task<IReadOnlyDictionary<Guid, int>> EgitmenDersSayilariAsync(CancellationToken ct = default);

    /// <summary>Kullanıcı kimliği → yardımcısı olduğu ders sayısı.</summary>
    Task<IReadOnlyDictionary<Guid, int>> YardimciDersSayilariAsync(CancellationToken ct = default);

    /// <summary>Bölüm kimliği → ders sayısı.</summary>
    Task<IReadOnlyDictionary<Guid, int>> BolumDersSayilariAsync(CancellationToken ct = default);

    /// <summary>Akademik dönem kimliği → ders sayısı.</summary>
    Task<IReadOnlyDictionary<Guid, int>> DonemDersSayilariAsync(CancellationToken ct = default);

    /// <summary>Kullanıcının dersteki yeri; derste değilse (ya da ders yoksa) boş.</summary>
    Task<DersteRol?> ErisimAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default);

    /// <summary>Dersin akademik dönemi arşivlenmiş mi (ders yoksa false).</summary>
    Task<bool> SaltOkunurMuAsync(Guid dersId, CancellationToken ct = default);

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

    Task<AkademikDonem?> IdIleGetirAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<AkademikDonem>> TumuAsync(CancellationToken ct = default);

    void Ekle(AkademikDonem donem);
}
